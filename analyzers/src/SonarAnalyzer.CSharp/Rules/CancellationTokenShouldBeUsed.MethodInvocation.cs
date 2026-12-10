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

namespace SonarAnalyzer.CSharp.Rules;

// S8949: the overload accepting a CancellationToken should be used instead of an overload that doesn't.
public sealed partial class CancellationTokenShouldBeUsed
{
    private readonly record struct MethodGroupKey(ITypeSymbol Type, string Name);

    internal const string DiagnosticIdS8949 = "S8949";
    private const string MessageFormatS8949 = "Pass the '{0}' to this method to allow cancellation of the operation, or use 'CancellationToken.None' to opt out explicitly.";
    private const string MessageFormatS8949Default = "Pass the '{0}' instead of 'default' to allow cancellation of the operation, or use 'CancellationToken.None' to opt out explicitly.";

    internal static readonly DiagnosticDescriptor RuleS8949 = DescriptorFactory.Create(DiagnosticIdS8949, "{0}");
    // Reused across calls: each call's ReplaceNode produces its own private tree, so there's no cross-call collision to guard against.
    private static readonly SyntaxAnnotation SpeculativeInvocationAnnotation = new();

    private static void AnalyzeInvocation(SonarSyntaxNodeReportingContext nodeContext, CtContext ctContext)
    {
        var invocation = (InvocationExpressionSyntax)nodeContext.Node;
        if (nodeContext.Model.GetSymbolInfo(invocation, nodeContext.Cancel).Symbol is IMethodSymbol method
            && !IsAlreadyConfiguredWithCancellation(nodeContext.Model, invocation, nodeContext.Cancel)
            && S8949MessageFormat(nodeContext.Model, invocation, method, ctContext) is { } messageFormat)
        {
            ReportIssue(nodeContext, invocation, ctContext.CtSource, messageFormat);
        }
    }

    // The message S8949 reports the call with, null if it does not report it.
    // An arg bound to a CT parameter means we are already on the CT overload - reported only if it's the 'default' sentinel.
    // Speculative binding would produce a duplicate CT arg and fail, so that case is handled directly.
    private static string S8949MessageFormat(SemanticModel model, InvocationExpressionSyntax invocation, IMethodSymbol method, CtContext ctContext)
    {
        if (CancellationTokenArguments(invocation, method).Any())
        {
            return HasExplicitCancellationTokenArgument(invocation, method) ? null : MessageFormatS8949Default;
        }
        return CanPassCancellationToken(model, invocation, method, ctContext) ? MessageFormatS8949 : null;
    }

    // True when the token in scope can be passed to the call: a same-named member (the method itself or an overload) has a CancellationToken parameter and the call still binds with it.
    private static bool CanPassCancellationToken(SemanticModel model, InvocationExpressionSyntax invocation, IMethodSymbol method, CtContext ctContext)
    {
        var (ctSource, owningMethod, candidateCache) = ctContext;
        var searchType = (method.ReducedFrom ?? method).ContainingType;
        var ctParamNames = candidateCache.GetOrAdd(new MethodGroupKey(searchType, method.Name), x =>
            x.Type
                .GetMembers(x.Name)
                .OfType<IMethodSymbol>()
                .Where(x => !x.IsHiddenFromIntelliSense)
                .Select(x => x.Parameters.FirstOrDefault(p => p.Type.NullableUnderlyingTypeOrSelf().Is(KnownType.System_Threading_CancellationToken))?.Name)
                .WhereNotNull()
                .Distinct()
                .ToImmutableArray());
        return !ctParamNames.IsDefaultOrEmpty && ctParamNames.Any(x => CanSpeculativelyPassCt(model, invocation, method, x, ctSource.Expression, owningMethod));
    }

    private static void ReportIssue(SonarSyntaxNodeReportingContext nodeContext, InvocationExpressionSyntax invocation, CtSource ctSource, string messageFormat) =>
        nodeContext.ReportIssue(
            RuleS8949,
            invocation.MethodCallIdentifier?.GetLocation() ?? invocation.GetLocation(),
            [ctSource.DeclarationToken?.ToSecondaryLocation()],
            string.Format(messageFormat, ctSource.Expression));

    // Already configured via .WithCancellation(...)/.ConfigureAwait(...)/.ToBlockingEnumerable(...) further down the chain.
    // [EnumeratorCancellation] is deliberately not checked: reference assemblies do not contain it and a call site never needs it, so whether the token takes effect is the producer's business.
    private static bool IsAlreadyConfiguredWithCancellation(SemanticModel model, InvocationExpressionSyntax invocation, CancellationToken cancel)
    {
        var current = invocation;
        while (OuterInvocation(current) is { } outerInvocation
            && model.GetSymbolInfo(outerInvocation, cancel).Symbol is IMethodSymbol outerMethod
            && IsConfiguredAsyncEnumerableCall(outerMethod))
        {
            if (TerminatesConfiguredChain(outerMethod, outerInvocation))
            {
                return true;
            }
            current = outerInvocation;
        }
        return false;

        // Misses longer '?.' chains, '!', and parenthesized receivers - should be replaced by a proper RightOfDot once NET-4740 is resolved.
        static InvocationExpressionSyntax OuterInvocation(ExpressionSyntax expression) =>
            expression.Parent switch
            {
                MemberAccessExpressionSyntax { Parent: InvocationExpressionSyntax outer } when outer.Expression.LeftOfDot == expression => outer,
                ConditionalAccessExpressionSyntax { WhenNotNull: InvocationExpressionSyntax outer } when outer.Expression.LeftOfDot == expression => outer,
                _ => null,
            };
    }

    private static bool CanSpeculativelyPassCt(
        SemanticModel model,
        InvocationExpressionSyntax invocation,
        IMethodSymbol calledMethod,
        string ctParamName,
        ExpressionSyntax ctSource,
        IMethodSymbol owningMethod)
    {
        var ctArg = SyntaxFactory.Argument(
            SyntaxFactory.NameColon(ctParamName.EscapedIdentifierName),
            default,
            ctSource);
        var modifiedInvocation = invocation.WithArgumentList(invocation.ArgumentList.AddArguments(ctArg)).WithAdditionalAnnotations(SpeculativeInvocationAnnotation);
        // A detached WithArgumentList() copy has Parent == null, which NREs Roslyn's binder on conditional-access
        // chains like x?.y.M() (https://github.com/dotnet/roslyn/issues/25262). ReplaceNode on the tree root keeps the parent chain intact.
        var speculatedNode = (ExpressionSyntax)invocation.SyntaxTree.GetRoot().ReplaceNode(invocation, modifiedInvocation).GetAnnotatedNodes(SpeculativeInvocationAnnotation).First();
        // Speculative binding also succeeds inside a static local function. Check the return type compatability too to avoid FPs (e.g. Task<int> vs Task<string>).
        // If the token-forwarded call now binds back to the owning method, we risk introducing endless recursion - unless it already recursed there before.
        return model.GetSpeculativeSymbolInfo(invocation.SpanStart, speculatedNode, SpeculativeBindingOption.BindAsExpression).Symbol
            is IMethodSymbol resolved
            && !(resolved.ReducedFrom ?? resolved).IsHiddenFromIntelliSense
            && model.Compilation.ClassifyConversion(resolved.ReturnType, calledMethod.ReturnType).IsImplicit
            && (!IsOwningMethod(resolved) || IsOwningMethod(calledMethod));

        bool IsOwningMethod(IMethodSymbol symbol) => (symbol.ReducedFrom ?? symbol).OriginalDefinition.Equals(owningMethod.OriginalDefinition);
    }
}
