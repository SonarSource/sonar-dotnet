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

namespace SonarAnalyzer.Core.Rules;

public abstract class PublicMethodWithMultidimensionalArrayBase<TSyntaxKind> : SonarDiagnosticAnalyzer<TSyntaxKind>
    where TSyntaxKind : struct, Enum
{
    private const string DiagnosticId = "S2368";

    protected abstract ImmutableArray<TSyntaxKind> SyntaxKindsOfInterest { get; }
    protected abstract Location IssueLocation(SyntaxNode node);
    protected abstract string MemberKind(SyntaxNode node);

    protected override string MessageFormat => "Make this {0} private or simplify its parameters to not use multidimensional/jagged arrays.";

    protected PublicMethodWithMultidimensionalArrayBase() : base(DiagnosticId) { }

    protected sealed override void Initialize(SonarAnalysisContext context) =>
        context.RegisterNodeAction(
            Language.GeneratedCodeRecognizer,
            c =>
            {
                if (IsNoncompliant(c.Model, c.Node))
                {
                    c.ReportIssue(SupportedDiagnostics[0], IssueLocation(c.Node), MemberKind(c.Node));
                }
            },
            SyntaxKindsOfInterest.ToArray());

    protected virtual bool IsNoncompliant(SemanticModel model, SyntaxNode node) =>
        IsPublicMethodWithMultidimensionalArrayParameters(MethodSymbolOfNode(model, node));

    protected virtual IMethodSymbol MethodSymbolOfNode(SemanticModel model, SyntaxNode node) =>
        model.GetDeclaredSymbol(node) as IMethodSymbol;

    protected static bool IsPublicMethodWithMultidimensionalArrayParameters(IMethodSymbol methodSymbol) =>
        methodSymbol is { IsOverride: false, IsPubliclyAccessible: true }
        && methodSymbol.InterfaceMembers().IsEmpty
        && MethodHasMultidimensionalArrayParameters(methodSymbol);

    private static bool MethodHasMultidimensionalArrayParameters(IMethodSymbol methodSymbol) =>
        methodSymbol.IsExtension && !methodSymbol.ContainingType.IsExtensionBlock
            ? methodSymbol.Parameters.Skip(1).Any(IsMultidimensionalArrayParameter)
            : methodSymbol.Parameters.Any(IsMultidimensionalArrayParameter); // Perf: Make sure the Any method of ImmutableArray is called when possible. Don't do `Skip(m.IsExtensionMethod ? 0 : 1)`

    private static bool IsMultidimensionalArrayParameter(IParameterSymbol param) =>
        param.Type is IArrayTypeSymbol arrayType
        && (arrayType.Rank > 1
            || IsJaggedArrayParam(param, arrayType));

    private static bool IsJaggedArrayParam(IParameterSymbol param, IArrayTypeSymbol arrayType) =>
        param.IsParams
            ? arrayType.ElementType is IArrayTypeSymbol { ElementType: IArrayTypeSymbol }
            : arrayType.ElementType is IArrayTypeSymbol;
}
