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

namespace SonarAnalyzer.Core.Rules
{
    public abstract class FlagsEnumWithoutInitializerBase<TSyntaxKind, TEnumMemberDeclarationSyntax> : SonarDiagnosticAnalyzer<TSyntaxKind>
        where TSyntaxKind : struct, Enum
        where TEnumMemberDeclarationSyntax : SyntaxNode
    {
        protected const string DiagnosticId = "S2345";
        private const int AllowedEmptyMemberCount = 3;

        protected abstract bool IsInitialized(TEnumMemberDeclarationSyntax member);

        protected override string MessageFormat => "Initialize all the members of this 'Flags' enumeration.";

        protected FlagsEnumWithoutInitializerBase() : base(DiagnosticId) { }

        protected sealed override void Initialize(SonarAnalysisContext context) =>
            context.RegisterNodeAction(
                Language.GeneratedCodeRecognizer,
                c =>
                {
                    if (c.Node.HasFlagsAttribute(c.Model) && !AreAllRequiredMembersInitialized(c.Node) && Language.Syntax.NodeIdentifier(c.Node) is { } identifier)
                    {
                        c.ReportIssue(Rule, identifier);
                    }
                },
                Language.SyntaxKind.EnumDeclaration);

        private bool AreAllRequiredMembersInitialized(SyntaxNode declaration)
        {
            var members = Language.Syntax.EnumMembers(declaration).Cast<TEnumMemberDeclarationSyntax>().ToList();
            var firstNonInitialized = members.FirstOrDefault(x => !IsInitialized(x));
            if (firstNonInitialized is null)
            {
                // All members initialized
                return true;
            }

            var firstInitialized = members.FirstOrDefault(x => IsInitialized(x));
            if (firstInitialized is null)
            {
                // No members initialized
                return members.Count <= AllowedEmptyMemberCount;
            }

            var firstInitializedIndex = members.IndexOf(firstInitialized);
            if (firstInitializedIndex >= AllowedEmptyMemberCount || members.IndexOf(firstNonInitialized) > firstInitializedIndex)
            {
                // Have first uninitialized member after the first initialized member, or
                // Have too many uninitialized in the beginning
                return false;
            }
            return members.Skip(firstInitializedIndex).All(x => IsInitialized(x));
        }
    }
}
