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

using System.IO;
using SonarAnalyzer.Core.AnalysisContext;
using SonarAnalyzer.Core.Rules;
using SonarAnalyzer.CSharp.Rules;
using SonarAnalyzer.Protobuf;

namespace SonarAnalyzer.Test.Rules;

[TestClass]
public class MetricsAnalyzerTest
{
    private const string AllMetricsFileName = "AllMetrics.cs";
    private const string RazorFileName = "Razor.razor";
    private const string CsHtmlFileName = "Razor.cshtml";
    private const string CSharpLatestFileName = "Metrics.Latest.cs";
    private const string ImportsRazorFileName = "_Imports.razor";
    private static readonly string BasePath = Path.Combine("Utilities", "MetricsAnalyzer");

    public TestContext TestContext { get; set; }

    [TestMethod]
    public void VerifyMetrics() =>
        CreateBuilder(false, AllMetricsFileName)
            .VerifyUtilityAnalyzer<MetricsInfo>(messages =>
                {
                    messages.Should().ContainSingle();
                    var metrics = messages.Single();
                    metrics.FilePath.Should().Be(Path.Combine(BasePath, AllMetricsFileName));
                    metrics.ClassCount.Should().Be(4);
                    metrics.CodeLine.Should().HaveCount(24);
                    metrics.CognitiveComplexity.Should().Be(1);
                    metrics.Complexity.Should().Be(2);
                    metrics.ExecutableLines.Should().HaveCount(5);
                    metrics.FunctionCount.Should().Be(1);
                    metrics.NoSonarComment.Should().ContainSingle();
                    metrics.NonBlankComment.Should().ContainSingle();
                    metrics.StatementCount.Should().Be(5);
                });

    // https://sonarsource.atlassian.net/browse/NET-5165
    // The generated XAML code is only analyzed with sonar.cs.analyzeGeneratedCode=true, so that is what is needed to hit this in practice.
    [TestMethod]
    public void VerifyMetrics_XamlGeneratedFile_Repro() =>
        CreateBuilder(false, analyzeGeneratedCode: true, "XamlGenerated.cs")
            .VerifyUtilityAnalyzer<MetricsInfo>(x =>
                {
                    var metrics = x.Should().ContainSingle().Subject;
                    metrics.FilePath.Should().Be(@"..\..\MainPage.xaml");
                    metrics.CodeLine.Should().BeEquivalentTo([3]);
                    // FP NET-5165: 11 is a line of the generated file, not of the .xaml. Expected: [3], like CodeLine.
                    metrics.ExecutableLines.Should().BeEquivalentTo([3, 11]);
                });

    [TestMethod]
    public void VerifyMetrics_Razor() =>
        CreateBuilder(false, RazorFileName, "Component.razor")
            .VerifyUtilityAnalyzer<MetricsInfo>(messages =>
                {
                    var orderedMessages = messages.OrderBy(x => x.FilePath, StringComparer.InvariantCulture).ToArray();
                    orderedMessages.Select(x => Path.GetFileName(x.FilePath)).Should().BeEquivalentTo(RazorFileName, "Component.razor");

                    var metrics = messages.Single(x => x.FilePath.EndsWith(RazorFileName));

                    metrics.ClassCount.Should().Be(1);
                    metrics.CodeLine.Should().BeEquivalentTo([1, 2, 3, 5, 8, 10, 13, 15, 16, 17, 19, 22, 23, 24, 26, 28, 29, 32, 33, 34, 36, 37, 39, 40, 43]);
                    metrics.CognitiveComplexity.Should().Be(3);
                    metrics.Complexity.Should().Be(4);
                    metrics.ExecutableLines.Should().BeEquivalentTo([3, 5, 13, 15, 17, 24, 28, 29, 32, 36, 39, 43]); // This is incorrect, see https://sonarsource.atlassian.net/browse/NET-2052
                    metrics.FunctionCount.Should().Be(1);
                    metrics.NoSonarComment.Should().BeEmpty();
                    metrics.NonBlankComment.Should().BeEquivalentTo([7, 8, 10, 15, 21, 22, 23, 28, 29, 32, 33, 36, 37, 38]);
                    metrics.StatementCount.Should().Be(13); // This is incorrect, see https://sonarsource.atlassian.net/browse/NET-2052
                });

    [TestMethod]
    // This is incorrect, see see https://sonarsource.atlassian.net/browse/NET-2052
    public void VerifyMetrics_Razor_Usings() =>
        CreateBuilder(false, ImportsRazorFileName)
            .VerifyUtilityAnalyzer<MetricsInfo>(messages =>
                {
                    var orderedMessages = messages.OrderBy(x => x.FilePath, StringComparer.InvariantCulture).ToArray();
                    orderedMessages.Select(x => Path.GetFileName(x.FilePath)).Should().BeEquivalentTo(ImportsRazorFileName);

                    var metrics = messages.Single(x => x.FilePath.EndsWith(ImportsRazorFileName));

                    metrics.ClassCount.Should().Be(0);
                    metrics.CodeLine.Should().BeEquivalentTo([1, 2, 4, 5]);  // FN: this file has only 3 lines. See: https://github.com/SonarSource/sonar-dotnet/issues/9288 and https://sonarsource.atlassian.net/browse/NET-2052
                    metrics.CognitiveComplexity.Should().Be(0);
                    metrics.Complexity.Should().Be(1);
                    metrics.ExecutableLines.Should().BeEquivalentTo(Array.Empty<int>());
                    metrics.FunctionCount.Should().Be(0);
                    metrics.NoSonarComment.Should().BeEmpty();
                    metrics.NonBlankComment.Should().BeEquivalentTo(Array.Empty<int>());
                    metrics.StatementCount.Should().Be(0);
                });

    [TestMethod]
    public void VerifyMetrics_CsHtml() =>
        CreateBuilder(false, CsHtmlFileName)
            .VerifyUtilityAnalyzer<MetricsInfo>(x =>
                // There should be no metrics messages for the cshtml files.
                x.Select(x => Path.GetFileName(x.FilePath)).Should().BeEmpty());

    [TestMethod]
    public void VerifyMetrics_Latest() =>
        CreateBuilder(false, CSharpLatestFileName)
            .VerifyUtilityAnalyzer<MetricsInfo>(messages =>
                {
                    messages.Should().ContainSingle();
                    var metrics = messages.Single();
                    metrics.ClassCount.Should().Be(4);
                    metrics.CodeLine.Should().HaveCount(41);
                    metrics.CognitiveComplexity.Should().Be(2);
                    metrics.Complexity.Should().Be(9);
                    metrics.ExecutableLines.Should().HaveCount(8); // 7, 9, 11, 23, 25, 35, 36, 44
                    metrics.FunctionCount.Should().Be(6);
                    metrics.NoSonarComment.Should().BeEmpty();
                    metrics.NonBlankComment.Should().ContainSingle();
                    metrics.StatementCount.Should().Be(8);
                });

    [TestMethod]
    public void VerifyMetrics_FilesDifferingOnlyByCase_NotMerged() =>
        new VerifierBuilder()
            .AddAnalyzer(() => new TestMetricsAnalyzer(Path.Combine(BasePath, TestContext.TestName), false))
            .AddSnippet("class First { void M() { } }", "Foo.cs")
            .AddSnippet("class Second { } class Third { }", "foo.cs")
            .WithProtobufPath(Path.Combine(BasePath, TestContext.TestName, "metrics.pb"))
            .VerifyUtilityAnalyzer<MetricsInfo>(x =>
                x.OrderBy(x => x.FilePath, StringComparer.Ordinal).Should().SatisfyRespectively(
                    x =>
                    {
                        x.FilePath.Should().EndWith("Foo.cs");
                        x.Should().BeEquivalentTo(new { ClassCount = 1, FunctionCount = 1 });
                    },
                    x =>
                    {
                        x.FilePath.Should().EndWith("foo.cs");
                        x.Should().BeEquivalentTo(new { ClassCount = 2, FunctionCount = 0 });
                    }));

    [TestMethod]
    public void Verify_NotRunForTestProject() =>
        CreateBuilder(true, AllMetricsFileName).VerifyUtilityAnalyzerProducesEmptyProtobuf();

    [TestMethod]
    [DataRow(AllMetricsFileName, true)]
    [DataRow("SomethingElse.cs", false)]
    public void Verify_UnchangedFiles(string unchangedFileName, bool expectedProtobufIsEmpty)
    {
        var builder = CreateBuilder(false, AllMetricsFileName)
            .WithAdditionalFilePath(AnalysisScaffolding.CreateSonarProjectConfigWithUnchangedFiles(TestContext, Path.Combine(BasePath, unchangedFileName)));
        if (expectedProtobufIsEmpty)
        {
            builder.VerifyUtilityAnalyzerProducesEmptyProtobuf();
        }
        else
        {
            builder.VerifyUtilityAnalyzer<TokenTypeInfo>(x => x.Should().NotBeEmpty());
        }
    }

    private VerifierBuilder CreateBuilder(bool isTestProject, params string[] fileNames) =>
        CreateBuilder(isTestProject, false, fileNames);

    private VerifierBuilder CreateBuilder(bool isTestProject, bool analyzeGeneratedCode, params string[] fileNames)
    {
        var testRoot = Path.Combine(BasePath, TestContext.TestName);
        return new VerifierBuilder()
            .AddAnalyzer(() => new TestMetricsAnalyzer(testRoot, isTestProject, analyzeGeneratedCode))
            .AddPaths(fileNames)
            .WithBasePath(BasePath)
            .WithOptions(LanguageOptions.CSharpLatest)
            .WithProtobufPath(Path.Combine(testRoot, "metrics.pb"));
    }

    // We need to set protected properties and this class exists just to enable the analyzer without bothering with additional files with parameters
    private sealed class TestMetricsAnalyzer : MetricsAnalyzer
    {
        private readonly string outPath;
        private readonly bool isTestProject;
        private readonly bool analyzeGeneratedCode;

        public TestMetricsAnalyzer(string outPath, bool isTestProject, bool analyzeGeneratedCode = false)
        {
            this.outPath = outPath;
            this.isTestProject = isTestProject;
            this.analyzeGeneratedCode = analyzeGeneratedCode;
        }

        protected override UtilityAnalyzerParameters ReadParameters(IAnalysisContext context)
        {
            var parameters = base.ReadParameters(context) with { IsAnalyzerEnabled = true, OutPath = outPath, IsTestProject = isTestProject };
            return analyzeGeneratedCode ? parameters with { AnalyzeGeneratedCode = true } : parameters;
        }
    }
}
