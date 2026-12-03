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

[ExportCodeFixProvider(LanguageNames.CSharp)]
public sealed class ArgumentSpecifiedForCallerInfoParameterCodeFix : SonarCodeFix
{
    private const string Title = "Remove argument";

    public override ImmutableArray<string> FixableDiagnosticIds => ImmutableArray.Create(ArgumentSpecifiedForCallerInfoParameter.DiagnosticId);

    protected override Task RegisterCodeFixesAsync(SyntaxNode root, SonarCodeFixContext context)
    {
        if (root.FindNode(context.Diagnostics.First().Location.SourceSpan, getInnermostNodeForTie: true).FirstAncestorOrSelf<ArgumentSyntax>() is { } argument
            && CanBeRemoved(argument))
        {
            context.RegisterCodeFix(
                Title,
                _ => Task.FromResult(context.Document.WithSyntaxRoot(root.RemoveNode(argument, SyntaxRemoveOptions.KeepNoTrivia))),
                context.Diagnostics);
        }
        return Task.CompletedTask;
    }

    private static bool CanBeRemoved(ArgumentSyntax argument) =>
        argument is { Parent: ArgumentListSyntax argumentList }
        && (argument.NameColon is not null || argumentList.Arguments.SkipWhile(x => x != argument).Skip(1).All(x => x.NameColon is not null));
}
