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
    public abstract class ExpectedExceptionAttributeShouldNotBeUsedBase<TSyntaxKind> : SonarDiagnosticAnalyzer<TSyntaxKind>
        where TSyntaxKind : struct, Enum
    {
        internal const string DiagnosticId = "S3431";

        protected abstract SyntaxNode FindExpectedExceptionAttribute(SyntaxNode node);
        protected abstract bool HasMultiLineBody(SyntaxNode node);
        protected abstract bool AssertInCatchFinallyBlock(SyntaxNode node);

        protected override string MessageFormat => "Replace the 'ExpectedException' attribute with a throw assertion or a try/catch block.";

        protected ExpectedExceptionAttributeShouldNotBeUsedBase() : base(DiagnosticId) { }

        protected override void Initialize(SonarAnalysisContext context) =>
            context.RegisterCompilationStartAction(c =>
                {
                    if (!ContainExpectedExceptionType(c.Compilation))
                    {
                        return;
                    }

                    c.RegisterNodeAction(
                        Language.GeneratedCodeRecognizer,
                        cc =>
                        {
                            if (FindExpectedExceptionAttribute(cc.Node) is { } attribute
                                && HasMultiLineBody(cc.Node)
                                && !AssertInCatchFinallyBlock(cc.Node))
                            {
                                cc.ReportIssue(Rule, attribute);
                            }
                        },
                        Language.SyntaxKind.MethodDeclarations);
                });

        private static bool ContainExpectedExceptionType(Compilation compilation) =>
            compilation.GetTypeByMetadataName(KnownType.Microsoft_VisualStudio_TestTools_UnitTesting_ExpectedExceptionAttribute) is not null
            || compilation.GetTypeByMetadataName(KnownType.NUnit_Framework_ExpectedExceptionAttribute) is not null;
    }
}
