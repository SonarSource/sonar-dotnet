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

using System.Globalization;
using System.IO;
using CS = SonarAnalyzer.CSharp.Rules;
using VB = SonarAnalyzer.VisualBasic.Rules;

namespace SonarAnalyzer.Test.Rules;

[TestClass]
public class DisablingRequestValidationTest
{
    private const string AspNetMvcVersion = "5.2.7";
    private const string WebConfig = "Web.config";

    public TestContext TestContext { get; set; }

    [TestMethod]
    public void DisablingRequestValidation_CS() =>
        CreateBuilderCS()
            .AddPaths("DisablingRequestValidation.cs")
            .Verify();

    [TestMethod]
    public void DisablingRequestValidation_CS_NoIssuesInTestCode() =>
         CreateBuilderCS()
            .AddPaths("DisablingRequestValidation.cs")
            .AddTestReference()
            .VerifyNoIssuesIgnoreErrors();

    [TestMethod]
    [DataRow(true, "Values")]
    [DataRow(true, "Formatting")]
    [DataRow(false, "UnexpectedContent")]
    public void DisablingRequestValidation_CS_WebConfig(bool expectIssues, string folder)
    {
        var webConfigPath = WebConfigPath(folder);
        VerifyAdditionalFiles(expectIssues, webConfigPath);
    }

    [TestMethod]
    public void DisablingRequestValidation_CS_CorruptAndNonExistingWebConfigs()
    {
        var corruptFilePath = WebConfigPath("Corrupt");
        var nonExistentFilePath = WebConfigPath("NonExsitingDirectory");
        VerifyAdditionalFiles(false, corruptFilePath, nonExistentFilePath);
    }

    [TestMethod]
    [DataRow("MultipleFiles", "SubFolder")]
    [DataRow("EdgeValues", "3.9", "5.6")]
    public void DisablingRequestValidation_CS_WebConfig_SubFolders(string folder, params string[] subFolders)
    {
        var newCulture = (CultureInfo)Thread.CurrentThread.CurrentCulture.Clone();
        // decimal.TryParse() from the implementation might not recognize "1.2" under different culture
        newCulture.NumberFormat.NumberDecimalSeparator = ",";
        using var scope = new CurrentCultureScope(newCulture);
        42.42.ToString().Should().Be("42,42");
        var rootDirectory = WebConfigDirectory(folder);
        var rootFile = Path.Combine(rootDirectory, WebConfig);
        var filesToAnalyze = new List<string> { rootFile };
        foreach (var subFolder in subFolders)
        {
            filesToAnalyze.Add(Path.Combine(rootDirectory, subFolder, WebConfig));
        }
        filesToAnalyze.Add(AnalysisScaffolding.CreateSonarProjectConfigWithFilesToAnalyze(TestContext, filesToAnalyze.ToArray()));
        CreateBuilderCS()
            .AddSnippet("// Nothing to see here")
            .WithAdditionalFilePath(AnalysisScaffolding.CreateSonarProjectConfigWithFilesToAnalyze(TestContext, filesToAnalyze.ToArray()))
            .AddAdditionalSourceFiles(filesToAnalyze.ToArray())
            .Verify();
    }

    [TestMethod]
    public void DisablingRequestValidation_CS_WebConfig_LowerCase()
    {
        var webConfigPath = WebConfigPath("LowerCase", "web.config");
        VerifyAdditionalFiles(true, webConfigPath);
    }

    [TestMethod]
    [DataRow(true, "TransformCustom", "Web.Custom.config")]
    [DataRow(false, "TransformDebug", "Web.Debug.config")]
    [DataRow(true, "TransformRelease", "Web.Release.config")]
    public void DisablingRequestValidation_CS_WebConfig_Transformation(bool expectIssues, string folder, string fileName) =>
        VerifyAdditionalFiles(expectIssues, WebConfigPath(folder, fileName));

    [TestMethod]
    public void DisablingRequestValidation_VB() =>
        CreateBuilderVB()
            .AddPaths("DisablingRequestValidation.vb")
            .WithOptions(LanguageOptions.FromVisualBasic14)
            .Verify();

    [TestMethod]
    public void DisablingRequestValidation_VB_WebConfig()
    {
        var webConfigPath = WebConfigPath("Values");
        CreateBuilderCS()
            .AddSnippet("// Nothing to see here")
            .WithAdditionalFilePath(AnalysisScaffolding.CreateSonarProjectConfigWithFilesToAnalyze(TestContext, webConfigPath))
            .AddAdditionalSourceFiles(webConfigPath)
            .Verify();
    }

    private static string WebConfigDirectory(string folder) =>
        Path.Combine("TestCases", "WebConfig", "DisablingRequestValidation", folder);

    private static string WebConfigPath(string folder, string fileName = WebConfig) =>
        Path.Combine(WebConfigDirectory(folder), fileName);

    private static VerifierBuilder CreateBuilderCS() =>
        new VerifierBuilder()
            .AddAnalyzer(() => new CS.DisablingRequestValidation())
            .AddReferences(NuGetMetadataReference.MicrosoftAspNetMvc(AspNetMvcVersion));

    private static VerifierBuilder CreateBuilderVB() =>
        new VerifierBuilder()
            .AddAnalyzer(() => new VB.DisablingRequestValidation())
            .AddReferences(NuGetMetadataReference.MicrosoftAspNetMvc(AspNetMvcVersion));

    private void VerifyAdditionalFiles(bool expectIssues, string additionalSourceFile, params string[] additionalFilesToAnalyze)
    {
        var withAdditionalSourceFiles = CreateBuilderCS()
            .AddSnippet("// Nothing to see here")
            .WithAdditionalFilePath(AnalysisScaffolding.CreateSonarProjectConfigWithFilesToAnalyze(TestContext, additionalFilesToAnalyze.Append(additionalSourceFile).ToArray()))
            .AddAdditionalSourceFiles(additionalSourceFile);
        if (expectIssues)
        {
            withAdditionalSourceFiles.Verify();
        }
        else
        {
            withAdditionalSourceFiles.VerifyNoIssues();
        }
    }
}
