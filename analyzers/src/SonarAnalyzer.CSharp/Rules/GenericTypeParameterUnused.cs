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

[DiagnosticAnalyzer(LanguageNames.CSharp)]
public sealed class GenericTypeParameterUnused : SonarDiagnosticAnalyzer
{
    private const string DiagnosticId = "S2326";
    private const string MessageFormat = "'{0}' is not used in the {1}.";

    private static readonly DiagnosticDescriptor Rule = DescriptorFactory.Create(DiagnosticId, MessageFormat);

    private static readonly SyntaxKind[] MethodModifiersToSkip =
    [
        SyntaxKind.AbstractKeyword,
        SyntaxKind.VirtualKeyword,
        SyntaxKind.OverrideKeyword
    ];

    public override ImmutableArray<DiagnosticDescriptor> SupportedDiagnostics { get; } = ImmutableArray.Create(Rule);

    protected override void Initialize(SonarAnalysisContext context)
    {
        context.RegisterNodeAction(c =>
            {
                if (c.Model.GetDeclaredSymbol(c.Node) is { } declarationSymbol)
                {
                    CheckGenericTypeParameters(c, declarationSymbol);
                }
            },
            SyntaxKind.MethodDeclaration,
            SyntaxKindEx.LocalFunctionStatement);

        context.RegisterNodeAction(c =>
            {
                if (!c.IsRedundantPositionalRecordContext())
                {
                    CheckGenericTypeParameters(c, c.ContainingSymbol);
                }
            },
            TypeDeclarations.Of(TypeDeclarationKinds.ClassOrStructLike | TypeDeclarationKinds.Interface));
    }

    private static void CheckGenericTypeParameters(SonarSyntaxNodeReportingContext c, ISymbol symbol)
    {
        var info = CreateParametersInfo(c);
        if (info?.Parameters is null || info.Parameters.Parameters.Count == 0)
        {
            return;
        }
        var typeParameterNames = info.Parameters.Parameters.Select(x => x.Identifier.Text).ToArray();
        var usedTypeParameters = UsedTypeParameters(c, symbol.DeclaringSyntaxReferences.Select(x => x.GetSyntax(c.Cancel)), typeParameterNames).ToHashSet();
        if (symbol is INamedTypeSymbol { IsClosed: true } closedType)
        {
            var derivedTypes = closedType.GetClosedDerivedTypeInfo(c.Cancel);
            if (!derivedTypes.IsComplete)
            {
                // FN: wrapped derived types are not representable as a type symbol, so the closed type is skipped. Accepted, very rare, no ticket.
                return;
            }
            // A closed type can only be derived in the same assembly. A type parameter that a derived type passes its own type parameter to cannot be removed.
            usedTypeParameters.UnionWith(TypeParametersUsedByDerivedTypes(closedType, derivedTypes.ClosedDerivedTypes));
        }
        foreach (var typeParameter in typeParameterNames.Where(x => !usedTypeParameters.Contains(x)))
        {
            c.ReportIssue(Rule, info.Parameters.Parameters.First(x => x.Identifier.Text == typeParameter), typeParameter, info.ContainerName);
        }
    }

    private static ParametersInfo CreateParametersInfo(SonarSyntaxNodeReportingContext c) =>
        c.Node switch
        {
            InterfaceDeclarationSyntax interfaceDeclaration => new ParametersInfo(interfaceDeclaration.TypeParameterList, "interface"),
            ClassDeclarationSyntax classDeclaration => new ParametersInfo(classDeclaration.TypeParameterList, "class"),
            StructDeclarationSyntax structDeclaration => new ParametersInfo(structDeclaration.TypeParameterList, "struct"),
            MethodDeclarationSyntax methodDeclaration when IsMethodCandidate(methodDeclaration, c.Model) => new ParametersInfo(methodDeclaration.TypeParameterList, "method"),
            var wrapper when LocalFunctionStatementSyntaxWrapper.IsInstance(wrapper) => new ParametersInfo(((LocalFunctionStatementSyntaxWrapper)c.Node).TypeParameterList, "local function"),
            var wrapper when RecordDeclarationSyntaxWrapper.IsInstance(wrapper) => new ParametersInfo(((RecordDeclarationSyntaxWrapper)c.Node).TypeParameterList, "record"),
            var wrapper when UnionDeclarationSyntaxWrapper.IsInstance(wrapper) => new ParametersInfo(((UnionDeclarationSyntaxWrapper)c.Node).TypeParameterList, "union"),
            _ => null
        };

    private static bool IsMethodCandidate(MethodDeclarationSyntax methodDeclaration, SemanticModel model) =>
        !methodDeclaration.Modifiers.Any(x => MethodModifiersToSkip.Contains(x.Kind()))
        && methodDeclaration.ExplicitInterfaceSpecifier is null
        && methodDeclaration.HasBodyOrExpressionBody
        && model.GetDeclaredSymbol(methodDeclaration) is { } methodSymbol
        && methodSymbol.IsChangeable();

    private static List<string> UsedTypeParameters(SonarSyntaxNodeReportingContext context, IEnumerable<SyntaxNode> declarations, string[] typeParameterNames) =>
        declarations.SelectMany(x => x.DescendantNodes())
            .OfType<IdentifierNameSyntax>()
            .Where(x => x.Parent is not TypeParameterConstraintClauseSyntax && typeParameterNames.Contains(x.Identifier.ValueText))
            .Select(x => x.EnsureCorrectSemanticModelOrDefault(context.Model)?.GetSymbolInfo(x).Symbol)
            .Where(x => x is { Kind: SymbolKind.TypeParameter })
            .Select(x => x.Name)
            .ToList();

    private static IEnumerable<string> TypeParametersUsedByDerivedTypes(INamedTypeSymbol closedType, ImmutableArray<INamedTypeSymbol> derivedTypes) =>
        derivedTypes
            .Select(x => x.BaseType)
            .Where(x => x is not null && x.OriginalDefinition.Equals(closedType))
            .SelectMany(x => closedType.TypeParameters.Where((_, i) => x.TypeArguments[i].AnyStructuralType(y => y is ITypeParameterSymbol)))
            .Select(x => x.Name);

    private sealed record ParametersInfo(TypeParameterListSyntax Parameters, string ContainerName);
}
