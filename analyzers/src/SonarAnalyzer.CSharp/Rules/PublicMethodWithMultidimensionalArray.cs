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
public sealed class PublicMethodWithMultidimensionalArray : PublicMethodWithMultidimensionalArrayBase<SyntaxKind>
{
    private static readonly ImmutableArray<SyntaxKind> KindsOfInterest = ImmutableArray.Create(
        SyntaxKind.MethodDeclaration,
        SyntaxKind.ConstructorDeclaration,
        SyntaxKind.ClassDeclaration,
        SyntaxKind.StructDeclaration,
        SyntaxKindEx.RecordDeclaration,
        SyntaxKindEx.RecordStructDeclaration,
        SyntaxKindEx.UnionDeclaration);

    protected override ILanguageFacade<SyntaxKind> Language => CSharpFacade.Instance;
    protected override ImmutableArray<SyntaxKind> SyntaxKindsOfInterest => KindsOfInterest;

    protected override Location IssueLocation(SyntaxNode node) =>
        Language.Syntax.NodeIdentifier(node)?.GetLocation();

    protected override string MemberKind(SyntaxNode node) =>
        node is MethodDeclarationSyntax ? "method" : "constructor";

    protected override bool IsNoncompliant(SemanticModel model, SyntaxNode node) =>
        node.IsKind(SyntaxKindEx.UnionDeclaration)
            ? DeclaresCaseTypes(node) && UnionCaseTypeConstructors(model, node).Any(IsPublicMethodWithMultidimensionalArrayParameters)
            : base.IsNoncompliant(model, node);

    protected override IMethodSymbol MethodSymbolOfNode(SemanticModel model, SyntaxNode node) =>
        node is TypeDeclarationSyntax typeDeclaration
            ? typeDeclaration.PrimaryConstructor(model)
            : base.MethodSymbolOfNode(model, node);

    private static bool DeclaresCaseTypes(SyntaxNode union) =>
        ((TypeDeclarationSyntax)union).ParameterList() is not null;

    private static IEnumerable<IMethodSymbol> UnionCaseTypeConstructors(SemanticModel model, SyntaxNode union) =>
        model.GetDeclaredSymbol(union) is INamedTypeSymbol unionSymbol
            ? unionSymbol.InstanceConstructors.Where(x => x.IsImplicitlyDeclared)
            : [];
}
