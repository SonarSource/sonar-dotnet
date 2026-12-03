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

using System.Runtime.CompilerServices;

namespace SonarAnalyzer.CSharp.Rules;

[DiagnosticAnalyzer(LanguageNames.CSharp)]
public sealed class ConsumeValueTaskCorrectly : SonarDiagnosticAnalyzer
{
    internal const string DiagnosticId = "S5034";
    internal const string MessageFormat = "{0}";

    // 'await', 'AsTask', 'Result' and '.GetAwaiter().GetResult()' should be called only once on a ValueTask
    private const string ConsumeOnlyOnceMessage = "Refactor this 'ValueTask' usage to consume it only once.";
    private const string SecondaryConsumeOnlyOnceMessage = "The 'ValueTask' is consumed here again";
    // 'Result' and '.GetAwaiter().GetResult()' should be consumed inside an 'if (valueTask.IsCompletedSuccessfully)'
    private const string ConsumeOnlyIfCompletedMessage = "Refactor this 'ValueTask' usage to consume the result only if the operation has completed successfully.";
    private const string AsTaskMethodName = "AsTask";
    private const string IsCompletedSuccessfullyPropertyName = "IsCompletedSuccessfully";

    private static readonly DiagnosticDescriptor Rule = DescriptorFactory.Create(DiagnosticId, MessageFormat);

    private static readonly ImmutableArray<KnownType> ValueTaskTypes =
        new[]
        {
            KnownType.System_Runtime_CompilerServices_ConfiguredValueTaskAwaitable,
            KnownType.System_Runtime_CompilerServices_ConfiguredValueTaskAwaitable_TResult,
            KnownType.System_Runtime_CompilerServices_ConfiguredValueTaskAwaitable_ConfiguredValueTaskAwaiter,
            KnownType.System_Runtime_CompilerServices_ValueTaskAwaiter,
            KnownType.System_Runtime_CompilerServices_ValueTaskAwaiter_TResult,
            KnownType.System_Threading_Tasks_ValueTask,
            KnownType.System_Threading_Tasks_ValueTask_TResult
        }.ToImmutableArray();

    public override ImmutableArray<DiagnosticDescriptor> SupportedDiagnostics => ImmutableArray.Create(Rule);

    protected override void Initialize(SonarAnalysisContext context) =>
        context.RegisterNodeAction(c =>
            {
                var walker = new ConsumeValueTaskWalker(c.Model);
                if (!walker.SafeVisit(c.Node))
                {
                    return;
                }

                foreach (var identifiers in walker.SymbolUsages.Values)
                {
                    if (identifiers.Count > 1)
                    {
                        c.ReportIssue(Rule, identifiers[0], identifiers.Skip(1).ToSecondaryLocations(SecondaryConsumeOnlyOnceMessage), ConsumeOnlyOnceMessage);
                    }
                }

                foreach (var identifier in walker.ConsumedButNotCompleted)
                {
                    c.ReportIssue(Rule, identifier, ConsumeOnlyIfCompletedMessage);
                }
            },
            // when visiting a method or another member with logic inside, lambdas and local functions will be visited as well
            SyntaxKind.ConstructorDeclaration,
            SyntaxKind.ConversionOperatorDeclaration,
            SyntaxKind.EventDeclaration,
            SyntaxKind.IndexerDeclaration,
            SyntaxKind.OperatorDeclaration,
            SyntaxKind.PropertyDeclaration,
            SyntaxKind.DestructorDeclaration,
            SyntaxKind.MethodDeclaration);

    private sealed class ConsumeValueTaskWalker : SafeCSharpSyntaxWalker
    {
        private readonly SemanticModel model;

        // The key is the 'ValueTask' variable symbol, the value is a list of identifiers where it is consumed
        public IDictionary<ISymbol, IList<SyntaxToken>> SymbolUsages { get; }

        // A list of 'ValueTask' identifiers on which '.Result' or '.GetAwaiter().GetResult()' has been invoked when the operation has not yet completed
        public IList<SyntaxToken> ConsumedButNotCompleted { get; }

        // List of 'ValueTask' symbols which have been accessed for 'IsCompletedSuccessfully'
        public ISet<ISymbol> VerifiedForSuccessfulCompletion { get; }

        public ConsumeValueTaskWalker(SemanticModel model)
        {
            this.model = model;
            SymbolUsages = new Dictionary<ISymbol, IList<SyntaxToken>>();
            ConsumedButNotCompleted = [];
            VerifiedForSuccessfulCompletion = new HashSet<ISymbol>();
        }

        /**
         * Check if 'await' is done on a 'ValueTask', directly or through 'ConfigureAwait(...)'
         */
        public override void VisitAwaitExpression(AwaitExpressionSyntax node)
        {
            if (ConsumedVariable(node.Expression) is { } variable)
            {
                AddToSymbolUsages(variable);
            }

            base.VisitAwaitExpression(node);
        }

        /**
         * Check if it's the wanted method on a ValueTask
         * - we treat AsTask() like await - always add it to the list
         * - for GetAwaiter().GetResult() - ignore the call if it's called inside an 'if (valueTask.IsCompletedSuccessfully)'
         */
        public override void VisitInvocationExpression(InvocationExpressionSyntax node)
        {
            if (node.IsMethodInvocation(ValueTaskTypes, AsTaskMethodName, model)
                && ConsumedVariable(node.Expression.LeftOfDot) is { } asTaskVariable)
            {
                AddToSymbolUsages(asTaskVariable);
            }

            if (node.IsMethodInvocation(ValueTaskTypes, nameof(TaskAwaiter.GetResult), model)
                && ConsumedVariable(node.Expression.LeftOfDot) is { } getResultVariable)
            {
                AddUnverifiedConsumption(getResultVariable);
            }

            base.VisitInvocationExpression(node);
        }

        /**
         * Check if ".Result" is accessed on a 'ValueTask'
         * - ignore the call if it's called inside an 'if (valueTask.IsCompletedSuccessfully)'
         */
        public override void VisitMemberAccessExpression(MemberAccessExpressionSyntax node)
        {
            if (node.IsPropertyInvocation(ValueTaskTypes, nameof(Task<>.Result), model)
                && ConsumedVariable(node.LeftOfDot) is { } variable)
            {
                AddUnverifiedConsumption(variable);
            }

            base.VisitMemberAccessExpression(node);
        }

        public override void VisitIfStatement(IfStatementSyntax node)
        {
            var valueTaskMemberAccess = node.Condition.DescendantNodesAndSelf().FirstOrDefault(x =>
                x is MemberAccessExpressionSyntax memberAccess
                && memberAccess.IsPropertyInvocation(ValueTaskTypes, IsCompletedSuccessfullyPropertyName, model));
            if (valueTaskMemberAccess is MemberAccessExpressionSyntax member
                && ConsumedVariable(member.LeftOfDot) is { } variable)
            {
                VerifiedForSuccessfulCompletion.Add(variable.Symbol);
            }
            base.VisitIfStatement(node);
        }

        private ValueTaskVariable? ConsumedVariable(ExpressionSyntax expression)
        {
            var receiver = WithoutParenthesesAndNullForgiving(expression);
            while (receiver is InvocationExpressionSyntax invocation && IsAwaiterOrConfigureAwait(invocation))
            {
                receiver = WithoutParenthesesAndNullForgiving(invocation.Expression.LeftOfDot);
            }

            return receiver is not null
                && model.GetSymbolInfo(receiver).Symbol is { Kind: SymbolKind.Field or SymbolKind.Local or SymbolKind.Parameter or SymbolKind.Property } symbol
                && symbol.SymbolType.IsAny(ValueTaskTypes)
                && receiver.GetIdentifier() is { } identifier
                && (symbol.Kind != SymbolKind.Property || symbol.IsAutoProperty())
                    ? new ValueTaskVariable(symbol, identifier)
                    : null;
        }

        private bool IsAwaiterOrConfigureAwait(InvocationExpressionSyntax invocation) =>
            invocation.IsMethodInvocation(ValueTaskTypes, nameof(Task.GetAwaiter), model)
            || invocation.IsMethodInvocation(ValueTaskTypes, nameof(Task.ConfigureAwait), model);

        private static ExpressionSyntax WithoutParenthesesAndNullForgiving(ExpressionSyntax expression) =>
            expression?.WithoutEnclosingParentheses.WithoutNullForgiving;

        private void AddUnverifiedConsumption(ValueTaskVariable variable)
        {
            if (!VerifiedForSuccessfulCompletion.Contains(variable.Symbol))
            {
                AddToSymbolUsages(variable);
                ConsumedButNotCompleted.Add(variable.Identifier);
            }
        }

        private void AddToSymbolUsages(ValueTaskVariable variable)
        {
            if (SymbolUsages.TryGetValue(variable.Symbol, out var identifiers))
            {
                identifiers.Add(variable.Identifier);
            }
            else
            {
                SymbolUsages.Add(variable.Symbol, [variable.Identifier]);
            }
        }
    }

    private readonly record struct ValueTaskVariable(ISymbol Symbol, SyntaxToken Identifier);
}
