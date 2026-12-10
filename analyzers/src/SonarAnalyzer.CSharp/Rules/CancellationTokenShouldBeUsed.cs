/*
 * SonarAnalyzer for .NET
 * Copyright (C) SonarSource Sàrl
 * mailto:info AT sonarsource DOT com
 *
 * You can redistribute and/or modify this program under the terms of
 * the Sonar Source-Available License Version 1, as published by SonarSource Sàrl.
 *
 * This program is distributed in the hope that it will be useful,
 * but WITHOUT ANY WARRANTY; without even the implied warranty of
 * MERCHANTABILITY or FITNESS FOR A PARTICULAR PURPOSE.
 * See the Sonar Source-Available License for more details.
 *
 * You should have received a copy of the Sonar Source-Available License
 * along with this program; if not, see https://sonarsource.com/license/ssal/
 */

using System.Collections.Concurrent;

namespace SonarAnalyzer.CSharp.Rules;

// S8949 (this file + .MethodInvocation.cs) and S9426 (.AwaitForEach.cs) both flag a missed opportunity to forward an
// accessible CancellationToken, just at different consumption sites (method calls vs. 'await foreach'). They're merged
// into one analyzer, split via partials per rule, so the "is a CancellationToken in scope for this method" computation
// below - the only part they actually share - runs once per method per compilation instead of twice.
[DiagnosticAnalyzer(LanguageNames.CSharp)]
public sealed partial class CancellationTokenShouldBeUsed : SonarDiagnosticAnalyzer
{
    private readonly record struct CtSource(ExpressionSyntax Expression, bool IsStatic, SyntaxToken? DeclarationToken);

    private readonly record struct CtOwner(ISymbol Symbol, ITypeSymbol Type)
    {
        public ExpressionSyntax Expression =>
            Symbol is IParameterSymbol || Symbol.IsStatic
                ? Symbol.Name.EscapedIdentifierName
                : SyntaxFactory.MemberAccessExpression(SyntaxKind.SimpleMemberAccessExpression, SyntaxFactory.ThisExpression(), Symbol.Name.EscapedIdentifierName);

        public CtSource ToSource(ExpressionSyntax expression) =>
            new(expression, Symbol.IsStatic, Symbol.FirstDeclaringReferenceIdentifier);
    }

    // The best member source for code that can use any member (instance code) and for static code, where an instance source is unusable.
    private readonly record struct MemberCtSources(CtSource? Any, CtSource? Static)
    {
        public CtSource? For(IMethodSymbol method) =>
            method.IsStatic ? Static : Any;
    }

    // The context of one code block; CandidateCache is shared by the whole compilation.
    private readonly record struct CtContext(CtSource CtSource, IMethodSymbol OwningMethod, ConcurrentDictionary<MethodGroupKey, ImmutableArray<string>> CandidateCache);

    private static readonly ImmutableArray<string> ExcludedHostLifetimeTokens = ImmutableArray.Create("ApplicationStarted", "ApplicationStopped");

    public override ImmutableArray<DiagnosticDescriptor> SupportedDiagnostics => ImmutableArray.Create(RuleS8949, RuleS9426);

    protected override void Initialize(SonarAnalysisContext context) =>
        context.RegisterCompilationStartAction(
            compilationStart =>
            {
                if (compilationStart.Compilation.GetTypeByMetadataName(KnownType.System_Threading_CancellationToken) is not null)
                {
                    var candidateCache = new ConcurrentDictionary<MethodGroupKey, ImmutableArray<string>>(); // distinct CT parameter names of CT-accepting overloads, per method group
                    var ctTypeCache = new ConcurrentDictionary<ITypeSymbol, IdentifierNameSyntax>(); // CT member name per owner type

                    compilationStart.RegisterSymbolStartAction(
                        symbolStart =>
                        {
                            var memberSources = FindMemberCtSources(ctTypeCache, MemberOwners((INamedTypeSymbol)symbolStart.Symbol));

                            symbolStart.RegisterCodeBlockStartAction<SyntaxKind>(
                                codeBlockStart =>
                                {
                                    // IMethodSymbol excludes field and property initializers (OwningSymbol is IFieldSymbol/IPropertySymbol),
                                    // where 'this' is not accessible and instance CT members cannot be referenced.
                                    if (!codeBlockStart.CodeBlock.SyntaxTree.IsGenerated(CSharpGeneratedCodeRecognizer.Instance)
                                        && codeBlockStart.OwningSymbol is IMethodSymbol owningMethod
                                        && (FindCtSource(ctTypeCache, ParameterOwners(owningMethod)) ?? memberSources.For(owningMethod)) is { } ctSource)
                                    {
                                        // Invocations in base()/this() initializer arguments are part of this code block
                                        // but 'this' is not accessible there. Skip them via span intersection (O(1));
                                        // static CT could be passed but the FN is acceptable, FPs are not. A constructor
                                        // can't be async, so this guard is a no-op for await-foreach-based node kinds.
                                        var initializerSpan = (codeBlockStart.CodeBlock as ConstructorDeclarationSyntax)?.Initializer?.Span;
                                        var ctContext = new CtContext(ctSource, owningMethod, candidateCache);
                                        codeBlockStart.RegisterNodeAction(
                                            nodeContext =>
                                            {
                                                if (initializerSpan?.Contains(nodeContext.Node.Span) != true)
                                                {
                                                    switch (nodeContext.Node.Kind())
                                                    {
                                                        case SyntaxKind.InvocationExpression:
                                                            AnalyzeInvocation(nodeContext, ctContext);
                                                            break;
                                                        case SyntaxKind.ForEachStatement:
                                                        case SyntaxKindEx.ForEachVariableStatement:
                                                            AnalyzeAwaitForEach(nodeContext, ctContext);
                                                            break;
                                                    }
                                                }
                                            },
                                            SyntaxKind.InvocationExpression,
                                            SyntaxKind.ForEachStatement,
                                            SyntaxKindEx.ForEachVariableStatement);
                                    }
                                });
                        },
                        SymbolKind.NamedType);
                }
            });

    private static CtOwner[] MemberOwners(INamedTypeSymbol type) =>
        type.GetMembers()
            .Where(x => AsFieldOrProperty(x) is { } fieldOrProp && !IsFixedCancelledToken(fieldOrProp) && fieldOrProp.SymbolType is not null)
            .Select(x => new CtOwner(x, x.SymbolType))
            .ToArray();

    private static IEnumerable<CtOwner> ParameterOwners(IMethodSymbol method) =>
        method.Parameters.Select(x => new CtOwner(x, x.Type));

    // A static method can not use an instance source. Select again among the static owners instead of dropping the best source, so a usable static one is not lost.
    private static MemberCtSources FindMemberCtSources(ConcurrentDictionary<ITypeSymbol, IdentifierNameSyntax> ctTypeCache, CtOwner[] memberOwners)
    {
        var any = FindCtSource(ctTypeCache, memberOwners);
        return new(any, any is null or { IsStatic: true } ? any : FindCtSource(ctTypeCache, memberOwners.Where(x => x.Symbol.IsStatic)));
    }

    /// <summary>
    /// Returns the source of the first owner that is a <see cref="CancellationToken"/>; otherwise of the first owner that wraps one (one level deep).
    /// A direct token wins over a wrapper regardless of declaration order. Within the same tier, declaration order decides.
    /// Returns <see langword="null"/> when no owner is or wraps a token.
    /// </summary>
    private static CtSource? FindCtSource(ConcurrentDictionary<ITypeSymbol, IdentifierNameSyntax> ctTypeCache, IEnumerable<CtOwner> owners)
    {
        foreach (var owner in owners)
        {
            if (owner.Type.Is(KnownType.System_Threading_CancellationToken))
            {
                return owner.ToSource(owner.Expression);
            }
        }

        foreach (var owner in owners)
        {
            if (FindOneLevelDeepCtSource(ctTypeCache, owner.Expression, owner.Type) is { } source)
            {
                return owner.ToSource(source);
            }
        }

        return null;
    }

    /// <summary>
    /// If <paramref name="ownerType"/> exposes a public non-static <see cref="CancellationToken"/> member, returns
    /// a member-access expression <c>ownerExpr.Member</c>; otherwise returns <see langword="null"/>.
    /// Results are cached in <paramref name="ctTypeCache"/> (null = no CT member on that type).
    /// </summary>
    private static ExpressionSyntax FindOneLevelDeepCtSource(ConcurrentDictionary<ITypeSymbol, IdentifierNameSyntax> ctTypeCache, ExpressionSyntax ownerExpr, ITypeSymbol ownerType)
    {
        if (ownerType.IsNullableOf(KnownType.System_Threading_CancellationToken))
        {
            return SyntaxFactory.InvocationExpression(
                SyntaxFactory.MemberAccessExpression(
                    SyntaxKind.SimpleMemberAccessExpression,
                    ownerExpr,
                    SyntaxFactory.IdentifierName(nameof(Nullable<>.GetValueOrDefault))));
        }

        if (ownerType is INamedTypeSymbol { TypeArguments.Length: 1, OriginalDefinition: { } originalDef } named
            && named.TypeArguments[0].Is(KnownType.System_Threading_CancellationToken)
            && originalDef.IsAny(KnownType.System_Threading_AsyncLocal_T, KnownType.System_Threading_ThreadLocal_T))
        {
            return SyntaxFactory.MemberAccessExpression(
                SyntaxKind.SimpleMemberAccessExpression,
                ownerExpr,
                SyntaxFactory.IdentifierName(nameof(AsyncLocal<>.Value)));
        }

        // OriginalDefinition normalizes to the unbound generic (List<int>.OriginalDefinition is List<T>),
        // so ComputeCtMemberName sees T-typed members as T, not CancellationToken — prevents suggesting
        // kvp.Value for KeyValuePair<string, CancellationToken>; all List<T> instantiations share one entry.
        var memberName = ctTypeCache.GetOrAdd(ownerType.OriginalDefinition, ComputeCtMemberName);
        return memberName is null
            ? null
            : SyntaxFactory.MemberAccessExpression(SyntaxKind.SimpleMemberAccessExpression, ownerExpr, memberName);
    }

    private static IdentifierNameSyntax ComputeCtMemberName(ITypeSymbol type)
    {
        foreach (var member in type.GetMembers())
        {
            if (member is { IsStatic: false, DeclaredAccessibility.IsAccessibleOutsideTheType: true }
                && AsFieldOrProperty(member) is { } fieldOrProp
                && fieldOrProp.SymbolType.Is(KnownType.System_Threading_CancellationToken)
                && !IsExcluded(member))
            {
                return fieldOrProp.Name.EscapedIdentifierName;
            }
        }

        return null;
    }

    // ApplicationStarted/ApplicationStopped are one-shot, already fired (or unreachable) by the time any caller runs.
    // ApplicationStopping is a live gate and remains eligible: https://learn.microsoft.com/en-us/dotnet/api/microsoft.extensions.hosting.ihostapplicationlifetime
    private static bool IsExcluded(ISymbol member) =>
        member.ContainingType.DerivesOrImplements(KnownType.Microsoft_Extensions_Hosting_IHostApplicationLifetime)
        && ExcludedHostLifetimeTokens.Contains(member.Name);

    private static ISymbol AsFieldOrProperty(ISymbol member) =>
        member switch
        {
            IFieldSymbol { IsImplicitlyDeclared: false } => member,
            IPropertySymbol { GetMethod: not null, IsIndexer: false } => member,
            _ => null
        };

    /// <summary>True for a readonly field / get-only property whose sole initializer is <c>new CancellationToken(true)</c> or <c>new(true)</c> —
    /// a fixed, always-cancelled sentinel. Only <see langword="true"/> qualifies; <see langword="false"/> behaves like <see cref="CancellationToken.None"/>.</summary>
    private static bool IsFixedCancelledToken(ISymbol fieldOrProp) =>
        fieldOrProp switch
        {
            IFieldSymbol { IsReadOnly: true } field => IsNewCancellationTokenTrue(SingleInitializer(field)),
            IPropertySymbol { SetMethod: null } property => IsNewCancellationTokenTrue(SingleInitializer(property)),
            _ => false,
        };

    private static ExpressionSyntax SingleInitializer(IFieldSymbol field) =>
        field.FirstSyntaxRef is VariableDeclaratorSyntax { Initializer: { } initializer }
            ? initializer.Value
            : null;

    private static ExpressionSyntax SingleInitializer(IPropertySymbol property) =>
        property.FirstSyntaxRef is PropertyDeclarationSyntax declaration
            ? declaration.Initializer?.Value ?? declaration.ExpressionBody?.Expression
            : null;

    private static bool IsNewCancellationTokenTrue(ExpressionSyntax expression) =>
        ObjectCreationFactory.TryCreate(expression) is { ArgumentList.Arguments: { Count: 1 } arguments }
        && arguments[0].Expression.IsKind(SyntaxKind.TrueLiteralExpression);

    // 'default' passes nothing, unlike CancellationToken.None, which is a deliberate opt-out. The same in S8949 and S9426.
    private static bool IsDefaultLiteral(ExpressionSyntax expression) =>
        expression.RemoveParentheses() is { RawKind: (int)SyntaxKind.DefaultExpression or (int)SyntaxKindEx.DefaultLiteralExpression };

    // Arguments bound to a CancellationToken parameter. ParameterLookup resolves named and reordered args correctly;
    // params CT[] is skipped because its element type (CancellationToken[]) does not match CT.
    private static IEnumerable<ArgumentSyntax> CancellationTokenArguments(InvocationExpressionSyntax invocation, IMethodSymbol method)
    {
        var paramLookup = new CSharpMethodParameterLookup(invocation.ArgumentList, method);
        return invocation.ArgumentList.Arguments.Where(x =>
            paramLookup.TryGetSymbol(x, out var param) && param.Type.NullableUnderlyingTypeOrSelf().Is(KnownType.System_Threading_CancellationToken));
    }
}
