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

namespace SonarAnalyzer.CSharp.Rules
{
    [DiagnosticAnalyzer(LanguageNames.CSharp)]
    public class CheckFileLicense : CheckFileLicenseBase
    {
        internal const string HeaderFormatDefaultValue = """
            /*
             * <Your-Product-Name>
             * Copyright (c) <Year-From>-<Year-To> <Your-Company-Name>
             *
             * Please configure this header in your SonarCloud/SonarQube quality profile.
             * You can also set it in SonarLint.xml additional file for SonarLint or standalone NuGet analyzer.
             */

            """;
        [RuleParameter(HeaderFormatRuleParameterKey, PropertyType.Text, "Expected copyright and license header.", HeaderFormatDefaultValue)]
        public override string HeaderFormat { get; set; } = HeaderFormatDefaultValue;

        protected override ILanguageFacade Language => CSharpFacade.Instance;
    }
}
