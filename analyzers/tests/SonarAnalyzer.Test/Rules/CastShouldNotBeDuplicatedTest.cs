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

using SonarAnalyzer.CSharp.Rules;

namespace SonarAnalyzer.Test.Rules;

[TestClass]
public class CastShouldNotBeDuplicatedTest
{
    private static readonly VerifierBuilder Builder = new VerifierBuilder<CastShouldNotBeDuplicated>();

    public TestContext TestContext { get; set; }

    [TestMethod]
    public void CastShouldNotBeDuplicated() =>
        Builder.AddPaths("CastShouldNotBeDuplicated.cs").Verify();

    [TestMethod]
    public void CastShouldNotBeDuplicated_CS_Latest() =>
        Builder.AddPaths("CastShouldNotBeDuplicated.Latest.cs")
            .WithOptions(LanguageOptions.CSharpLatest)
            .WithoutIdeAnalysisCheck("The callback is on the case label or pattern, but the issue is reported on casts in the following statements. NET-5220")
            .Verify();

#if NET

    [TestMethod]
    public void CastShouldNotBeDuplicated_MvcView() =>
        Builder
            .AddSnippet("""
                public class Base {}
                public class Derived: Base
                {
                    public int Prop { get; set; }
                }
                """)
            .AddPaths("CastShouldNotBeDuplicated.cshtml")
            .WithAdditionalFilePath(AnalysisScaffolding.CreateSonarProjectConfig(TestContext, ProjectType.Product))
            .VerifyNoIssues();

#endif

}
