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

namespace SonarAnalyzer.CSharp.Rules;

// S9426: "await foreach" loops should use an available cancellation token.
public sealed partial class CancellationTokenShouldBeUsed
{
    internal const string DiagnosticIdS9426 = "S9426";
    private const string MessageFormatS9426 = "Pass the '{0}' to this 'await foreach' via 'WithCancellation' to allow cancellation of the operation.";
    private const string WithCancellation = "WithCancellation";
    private const string ToBlockingEnumerable = "ToBlockingEnumerable";

    internal static readonly DiagnosticDescriptor RuleS9426 = DescriptorFactory.Create(DiagnosticIdS9426, MessageFormatS9426);
    private static readonly string[] WithCancellationOrConfigureAwait = [WithCancellation, nameof(Task.ConfigureAwait), ToBlockingEnumerable];

    private static void AnalyzeAwaitForEach(SonarSyntaxNodeReportingContext context, CtContext ctContext)
    {
        if (CommonForEachStatementSyntaxWrapper.IsInstance(context.Node)
            && (CommonForEachStatementSyntaxWrapper)context.Node is { AwaitKeyword.RawKind: (int)SyntaxKind.AwaitKeyword, Expression: { } foreachExpression }
            && UnwrapConfiguredAsyncEnumerable(context, (ExpressionSyntax)foreachExpression.RemoveParentheses(), ctContext) is { } sourceExpression
            && context.Model.GetTypeInfo(sourceExpression, context.Cancel).Type is { } expressionType
            && (expressionType.Is(KnownType.System_Collections_Generic_IAsyncEnumerable_T) || expressionType.Implements(KnownType.System_Collections_Generic_IAsyncEnumerable_T))
            && !IsTokenPassedOrPassableToProducer(context, sourceExpression, ctContext))
        {
            context.ReportIssue(
                RuleS9426,
                sourceExpression.GetIdentifier()?.GetLocation() ?? sourceExpression.GetLocation(),
                [ctContext.CtSource.DeclarationToken?.ToSecondaryLocation()],
                messageArgs: ctContext.CtSource.Expression.ToString());
        }
    }

    // Peels off chained WithCancellation/ConfigureAwait calls (either order) to reach the real source - see rspec Exceptions.
    // Null once WithCancellation is found - already excluded - or once S8949 reports a call of the chain. Deliberately inline-only: a variable already holding
    // ConfiguredCancelableAsyncEnumerable<T> may carry a token applied upstream that we have no way to verify.
    private static ExpressionSyntax UnwrapConfiguredAsyncEnumerable(SonarSyntaxNodeReportingContext context, ExpressionSyntax expression, CtContext ctContext)
    {
        while (expression is InvocationExpressionSyntax { Expression.LeftOfDot: { } receiver } invocation
            && context.Model.GetSymbolInfo(invocation, context.Cancel).Symbol is IMethodSymbol method
            && IsConfiguredAsyncEnumerableCall(method))
        {
            if (TerminatesConfiguredChain(method, invocation) || IsReportedByS8949(context, invocation, method, ctContext))
            {
                return null;
            }
            expression = (ExpressionSyntax)receiver.RemoveParentheses();
        }
        return expression;
    }

    private static bool IsConfiguredAsyncEnumerableCall(IMethodSymbol method) =>
        method.IsAny(KnownType.System_Threading_Tasks_TaskAsyncEnumerableExtensions, WithCancellationOrConfigureAwait)
        || method.IsAny(KnownType.System_Runtime_CompilerServices_ConfiguredCancelableAsyncEnumerable_T, WithCancellationOrConfigureAwait);

    private static bool TerminatesConfiguredChain(IMethodSymbol method, InvocationExpressionSyntax invocation) =>
        (method.Name is WithCancellation or ToBlockingEnumerable) && HasExplicitCancellationTokenArgument(invocation, method);

    private static bool HasExplicitCancellationTokenArgument(InvocationExpressionSyntax invocation, IMethodSymbol method) =>
        CancellationTokenArguments(invocation, method).Any(x => !IsDefaultLiteral(x.Expression));

    // S8949 reports the call (a 'default' token, or a token that could be passed), so S9426 leaves it to S8949 to avoid reporting it twice.
    // While S8949 is disabled, S9426 reports the call itself.
    private static bool IsReportedByS8949(SonarSyntaxNodeReportingContext context, InvocationExpressionSyntax invocation, IMethodSymbol method, CtContext ctContext) =>
        RuleS8949.IsEnabled(context) && S8949MessageFormat(context.Model, invocation, method, ctContext) is not null;

    // A token passed to a CancellationToken parameter of the producer is used by it, with or without [EnumeratorCancellation] - see rspec Exceptions.
    // A producer call S8949 reports (a 'default' token, or a token that could be passed) is left to S8949.
    // The producer call might be stored in a variable before the loop rather than inlined - ResolveAssignedValue looks through that.
    private static bool IsTokenPassedOrPassableToProducer(SonarSyntaxNodeReportingContext context, ExpressionSyntax expression, CtContext ctContext) =>
        Unwrap(ResolveAssignedValue(expression)) is InvocationExpressionSyntax invocation
        && context.Model.GetSymbolInfo(invocation, context.Cancel).Symbol is IMethodSymbol method
        && (HasExplicitCancellationTokenArgument(invocation, method) || IsReportedByS8949(context, invocation, method, ctContext));

    // NET-5375: local until the shared walking helpers exist. Looks through parentheses and '!' only. Other wrappers (casts, '?.') and expressions with several
    // operands ('??', '?:') are not handled, which is the FP tracked by NET-5410.
    private static ExpressionSyntax Unwrap(ExpressionSyntax expression) =>
        expression switch
        {
            ParenthesizedExpressionSyntax { Expression: { } inner } => Unwrap(inner),
            PostfixUnaryExpressionSyntax { RawKind: (int)SyntaxKindEx.SuppressNullableWarningExpression, Operand: { } operand } => Unwrap(operand),
            _ => expression,
        };

    // Walks back through simple, unambiguous reassignments/declarations only - bails out (stops) on loops or branches
    // where the value could differ, so this never turns a real issue into a missed one with any confidence loss.
    private static ExpressionSyntax ResolveAssignedValue(ExpressionSyntax expression)
    {
        while (Unwrap(expression) is IdentifierNameSyntax identifier
            && CSharpFacade.Instance.AssignmentFinder.FindLinearPrecedingAssignment(identifier.Identifier.ValueText, identifier) is PrecedingAssignment.Found { Assignment: ExpressionSyntax resolved })
        {
            expression = resolved;
        }
        return expression;
    }
}
