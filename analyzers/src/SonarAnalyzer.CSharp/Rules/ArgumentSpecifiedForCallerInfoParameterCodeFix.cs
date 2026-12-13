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

using static Microsoft.CodeAnalysis.CSharp.SyntaxFactory;

namespace SonarAnalyzer.CSharp.Rules;

[ExportCodeFixProvider(LanguageNames.CSharp)]
public sealed class ArgumentSpecifiedForCallerInfoParameterCodeFix : SonarCodeFix
{
    private const string Title = "Remove argument";

    public override ImmutableArray<string> FixableDiagnosticIds => ImmutableArray.Create(ArgumentSpecifiedForCallerInfoParameter.DiagnosticId);

    protected override async Task RegisterCodeFixesAsync(SyntaxNode root, SonarCodeFixContext context)
    {
        if (root.FindNode(context.Diagnostics.First().Location.SourceSpan, getInnermostNodeForTie: true).FirstAncestorOrSelf<ArgumentSyntax>() is { Parent: ArgumentListSyntax argumentList } argument
            && CanBeRemoved(argument)
            && await HasNoSideEffects(argument, context).ConfigureAwait(false))
        {
            context.RegisterCodeFix(
                Title,
                _ => Task.FromResult(context.Document.WithSyntaxRoot(RemoveArgument(root, argumentList, argument))),
                context.Diagnostics);
        }
    }

    private static bool CanBeRemoved(ArgumentSyntax argument) =>
        argument.Parent is ArgumentListSyntax argumentList
        && argumentList.Arguments.SkipWhile(x => x != argument).Skip(1).All(x => x.NameColon is not null);

    // Removing the argument also removes the evaluation of its expression, so only constants, which can't have side effects, are supported.
    private static async Task<bool> HasNoSideEffects(ArgumentSyntax argument, SonarCodeFixContext context) =>
        await context.Document.GetSemanticModelAsync(context.Cancel).ConfigureAwait(false) is { } model
        && model.GetConstantValue(argument.Expression, context.Cancel).HasValue;

    private static SyntaxNode RemoveArgument(SyntaxNode root, ArgumentListSyntax argumentList, ArgumentSyntax argument)
    {
        var index = argumentList.Arguments.IndexOf(argument);
        var hasPrev = index > 0;
        var hasNext = index < argumentList.Arguments.Count - 1;
        var comments = CommentsToPreserve(argumentList, index);
        var multiline = IsMultiline(argumentList, index);
        var indent = argument.GetLeadingTrivia().FirstOrDefault(x => x.IsKind(SyntaxKind.WhitespaceTrivia));
        var endOfLine = argumentList.DescendantTrivia().FirstOrDefault(x => x.IsKind(SyntaxKind.EndOfLineTrivia));

        var removeOptions = SyntaxRemoveOptions.KeepNoTrivia;
        if (comments.Count == 0 && hasPrev && !hasNext && argument.GetTrailingTrivia().Any(IsEol))
        {
            removeOptions |= SyntaxRemoveOptions.KeepEndOfLine;
        }
        var newList = argumentList.RemoveNode(argument, removeOptions);

        if (comments.Count == 0)
        {
            return root.ReplaceNode(argumentList, newList);
        }
        else if (hasNext)
        {
            var next = newList.Arguments[index];
            var leading = new List<SyntaxTrivia>();
            foreach (var comment in comments)
            {
                if (multiline)
                {
                    leading.Add(Indent(indent));
                    leading.Add(comment);
                    leading.Add(EndOfLine(endOfLine));
                }
                else
                {
                    leading.Add(comment);
                    leading.Add(Space);
                }
            }
            leading.AddRange(next.GetLeadingTrivia());
            newList = newList.WithArguments(newList.Arguments.Replace(next, next.WithLeadingTrivia(leading)));
        }
        else if (hasPrev)
        {
            var previous = newList.Arguments[index - 1];
            var trailing = previous.GetTrailingTrivia();
            foreach (var comment in comments)
            {
                trailing = trailing.Add(EndsWithEol(trailing) ? Indent(indent) : Space).Add(comment);
                if (multiline)
                {
                    trailing = trailing.Add(EndOfLine(endOfLine));
                }
            }
            newList = newList.WithArguments(newList.Arguments.Replace(previous, previous.WithTrailingTrivia(trailing)));
        }
        else
        {
            var closeLeading = new List<SyntaxTrivia>();
            foreach (var comment in comments)
            {
                if (multiline)
                {
                    closeLeading.Add(Indent(indent));
                    closeLeading.Add(comment);
                    closeLeading.Add(EndOfLine(endOfLine));
                }
                else
                {
                    if (closeLeading.Count > 0)
                    {
                        closeLeading.Add(Space);
                    }
                    closeLeading.Add(comment);
                }
            }
            closeLeading.AddRange(newList.CloseParenToken.LeadingTrivia);
            newList = newList.WithCloseParenToken(newList.CloseParenToken.WithLeadingTrivia(closeLeading));
        }
        return root.ReplaceNode(argumentList, newList);
    }

    private static bool IsMultiline(ArgumentListSyntax argumentList, int index)
    {
        var hasPrev = index > 0;
        var hasNext = index < argumentList.Arguments.Count - 1;

        return argumentList.Arguments[index].DescendantTrivia().Any(IsEol)
            || (hasPrev && argumentList.Arguments.GetSeparator(index - 1).TrailingTrivia.Any(IsEol))
            || (hasNext && argumentList.Arguments.GetSeparator(index).TrailingTrivia.Any(IsEol))
            || argumentList.CloseParenToken.LeadingTrivia.Any(IsEol);
    }

    private static List<SyntaxTrivia> CommentsToPreserve(ArgumentListSyntax argumentList, int index)
    {
        var comments = new List<SyntaxTrivia>();
        if (index > 0)
        {
            // Removing the argument removes the separator in front of it.
            comments.AddRange(argumentList.Arguments.GetSeparator(index - 1).TrailingTrivia.Where(IsComment));
        }
        else if (argumentList.Arguments.Count > 1)
        {
            // Removing the first argument removes the separator behind it.
            comments.AddRange(argumentList.Arguments.GetSeparator(index).TrailingTrivia.Where(IsComment));
        }
        comments.AddRange(argumentList.Arguments[index].DescendantTrivia().Where(IsComment));
        return comments;
    }

    private static bool EndsWithEol(SyntaxTriviaList trivia) =>
        trivia.Count > 0 && IsEol(trivia.Last());

    private static SyntaxTrivia Indent(SyntaxTrivia indent) =>
        indent.IsKind(SyntaxKind.WhitespaceTrivia) ? indent : Space;

    private static SyntaxTrivia EndOfLine(SyntaxTrivia endOfLine) =>
        IsEol(endOfLine) ? endOfLine : CarriageReturnLineFeed;

    private static bool IsComment(SyntaxTrivia trivia) =>
        trivia.IsKind(SyntaxKind.SingleLineCommentTrivia)
        || trivia.IsKind(SyntaxKind.MultiLineCommentTrivia)
        || trivia.IsKind(SyntaxKind.SingleLineDocumentationCommentTrivia)
        || trivia.IsKind(SyntaxKind.MultiLineDocumentationCommentTrivia);

    private static bool IsEol(SyntaxTrivia trivia) =>
        trivia.IsKind(SyntaxKind.EndOfLineTrivia);
}
