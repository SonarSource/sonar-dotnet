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

using SonarAnalyzer.Core.Trackers;

namespace SonarAnalyzer.VisualBasic.Rules;

[DiagnosticAnalyzer(LanguageNames.VisualBasic)]
public sealed class ExecutingSqlQueries : ExecutingSqlQueriesBase<SyntaxKind, ExpressionSyntax, IdentifierNameSyntax>
{
    protected override ILanguageFacade<SyntaxKind> Language { get; } = VisualBasicFacade.Instance;

    protected override ExpressionSyntax ArgumentAtIndex(InvocationContext context, int index) =>
        context.Node is InvocationExpressionSyntax invocation
            ? invocation.ArgumentList.Get(index)
            : null;

    protected override ExpressionSyntax ArgumentAtIndex(ObjectCreationContext context, int index) =>
        context.Node is ObjectCreationExpressionSyntax objectCreation
            ? objectCreation.ArgumentList.Get(index)
            : null;

    protected override ExpressionSyntax AssignedValue(PropertyAccessContext context) =>
        context.Node is MemberAccessExpressionSyntax setter && setter.IsLeftSideOfAssignment
            ? ((AssignmentStatementSyntax)setter.SelfOrTopParenthesizedExpression.Parent).Right.RemoveParentheses()
            : null;

    protected override bool IsTracked(ExpressionSyntax expression, SyntaxBaseContext context) =>
        expression is not null && (IsSensitiveExpression(expression, context.Model) || IsTrackedVariableDeclaration(expression, context));

    protected override bool IsSensitiveExpression(ExpressionSyntax expression, SemanticModel model) =>
        IsConcatenation(expression, model)
        || (expression is InterpolatedStringExpressionSyntax interpolation && HasNonConstantInterpolation(interpolation, model))
        || (expression is InvocationExpressionSyntax invocation && IsInvocationOfInterest(invocation, model));

    protected override SyntaxToken SecondaryIdentifier(ExpressionSyntax node, string identifierNameToFind) =>
        node?.Parent switch
        {
            EqualsValueSyntax { Parent: VariableDeclaratorSyntax declarationSyntax } =>
                declarationSyntax.Names.FirstOrDefault(x => x.Identifier.ValueText.Equals(identifierNameToFind, StringComparison.OrdinalIgnoreCase))?.Identifier ?? default,
            AssignmentStatementSyntax assignment => assignment.Left.GetIdentifier() ?? default,
            _ => default,
        };

    private static bool IsInvocationOfInterest(InvocationExpressionSyntax invocation, SemanticModel model) =>
        (invocation.IsMethodInvocation(KnownType.System_String, "Format", model) || invocation.IsMethodInvocation(KnownType.System_String, "Concat", model))
        && !AllConstants(invocation.ArgumentList.Arguments.ToList(), model);

    private static bool IsConcatenation(ExpressionSyntax expression, SemanticModel model) =>
        IsConcatenationOperator(expression)
        && expression is BinaryExpressionSyntax concatenation
        && !IsConcatenationOfConstants(concatenation, model);

    private static bool HasNonConstantInterpolation(InterpolatedStringExpressionSyntax interpolation, SemanticModel model) =>
        interpolation.Contents.OfType<InterpolationSyntax>().Any(x => !IsConstantOrConditionalOfConstants(x.Expression, model, requireString: true));

    private static bool AllConstants(List<ArgumentSyntax> arguments, SemanticModel model) =>
        arguments.TrueForAll(x => IsConstantOrConditionalOfConstants(x.GetExpression(), model));

    private static bool IsConcatenationOperator(SyntaxNode node) =>
        node.IsKind(SyntaxKind.ConcatenateExpression)
        || node.IsKind(SyntaxKind.AddExpression);

    private static bool IsConcatenationOfConstants(BinaryExpressionSyntax binaryExpression, SemanticModel model)
    {
        if (model.GetTypeInfo(binaryExpression).Type is not null && IsConstantOrConditionalOfConstants(binaryExpression.Right, model))
        {
            var nestedLeft = binaryExpression.Left;
            var nestedBinary = nestedLeft as BinaryExpressionSyntax;
            while (nestedBinary is not null)
            {
                if (IsConstantOrConditionalOfConstants(nestedBinary.Right, model)
                    && (IsConcatenationOperator(nestedBinary) || nestedBinary.HasConstantValue(model, strict: true)))
                {
                    nestedLeft = nestedBinary.Left;
                    nestedBinary = nestedLeft as BinaryExpressionSyntax;
                }
                else
                {
                    return false;
                }
            }
            return IsConstantOrConditionalOfConstants(nestedLeft, model);
        }
        return false;
    }

    private static bool IsConstantOrConditionalOfConstants(ExpressionSyntax expression, SemanticModel model, bool requireString = false)
    {
        if (expression.HasConstantValue(model, strict: true))
        {
            return !requireString || model.GetTypeInfo(expression).Type?.SpecialType == SpecialType.System_String;
        }

        return expression.RemoveParentheses() is TernaryConditionalExpressionSyntax conditional
            && model.GetTypeInfo(conditional).Type?.SpecialType == SpecialType.System_String
            && IsConstantOrConditionalOfConstants(conditional.WhenTrue, model, requireString: true)
            && IsConstantOrConditionalOfConstants(conditional.WhenFalse, model, requireString: true);
    }
}
