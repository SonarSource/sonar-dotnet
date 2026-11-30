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

namespace SonarAnalyzer.TestFramework.Test.Common;

[TestClass]
public class SdkPathProviderTest
{
    public TestContext TestContext { get; set; }

    private static AnalyzerFileReference RazorSourceGenerator =>
        SdkPathProvider.SourceGenerators.Single(x => x.FullPath.EndsWith("Microsoft.CodeAnalysis.Razor.Compiler.dll"));

    [TestMethod]
    public void SourceGenerators_ContainsRazorSourceGenerator() =>
        SdkPathProvider.SourceGenerators.Should()
            .Contain(x => x.FullPath.EndsWith(Path.Combine("Sdks", "Microsoft.NET.Sdk.Razor", "source-generators", "Microsoft.CodeAnalysis.Razor.Compiler.dll")));

    [TestMethod]
    public void RazorSourceGenerator_ExistsLocally() =>
        File.Exists(RazorSourceGenerator.FullPath).Should().BeTrue();

    [TestMethod]
    public void RazorSourceGenerator_LoadsCorrectAssembly() =>
        RazorSourceGenerator.GetAssembly().GetName().Name.Should().Be("Microsoft.CodeAnalysis.Razor.Compiler");

    [TestMethod]
    public void LatestSdkVersion_ReturnsAssemblyMajor()
    {
        var latestSdkFolder = SdkPathProvider.LatestSdkFolder();
        var latestVersion = Version(latestSdkFolder);
        latestVersion.Major.Should().Be(typeof(object).Assembly.GetName().Version.Major);
    }

    [TestMethod]
    public void LatestAspNetCoreSdkFolder_ContainsAssembly() =>
        File.Exists(Path.Combine(SdkPathProvider.LatestAspNetCoreSdkFolder(), "Microsoft.AspNetCore.dll")).Should().BeTrue();

    [TestMethod]
    public void LatestSdkVersion_PathDoesNotExists() =>
        FluentActions.Invoking(() => SdkPathProvider.LatestFolder("C:\\NonExistingPath", "dotnet.dll")).Should().Throw<NotSupportedException>();

    [TestMethod]
    public void LatestFolder_SkipsFoldersWithoutAssembly()
    {
        var assemblyPath = TestFiles.TestPath(TestContext, Path.Combine("1.0.0", "dotnet.dll"));
        File.Copy(typeof(object).Assembly.Location, assemblyPath, true);
        var withAssembly = Directory.GetParent(assemblyPath);
        Directory.CreateDirectory(Path.Combine(withAssembly.Parent.FullName, "99.0.0"));
        SdkPathProvider.LatestFolder(withAssembly.Parent.FullName, "dotnet.dll").Should().Be(withAssembly.FullName);
    }

    [TestMethod]
    public void LatestFolder_NoFolderContainsAssembly_Throws()
    {
        var root = Directory.CreateDirectory(TestFiles.TestPath(TestContext, "1.0.0")).Parent.FullName;
        FluentActions.Invoking(() => SdkPathProvider.LatestFolder(root, "dotnet.dll")).Should().Throw<NotSupportedException>()
            .WithMessage($"No folder in '{root}' contains 'dotnet.dll'.");
    }

    [TestMethod]
    public void LatestSdkFolder_ReturnLatest()
    {
        var latestSdkFolder = SdkPathProvider.LatestSdkFolder();
        var latestVersion = Version(latestSdkFolder);
        var parentDirectory = Directory.GetParent(latestSdkFolder);
        parentDirectory.Name.Should().Be("sdk", "Parent directory of the latest SDK should be 'sdk'");
        Directory.GetDirectories(parentDirectory.FullName, $"{typeof(object).Assembly.GetName().Version.Major}.*")
            .Where(x => File.Exists(Path.Combine(x, "dotnet.dll")))
            .Should().NotContain(x => IsHigherVersion(x, latestVersion), "There should be no SDK folders with a higher version number than the latest SDK folder");
    }

    private static bool IsHigherVersion(string directory, Version referenceVersion) =>
        Version(directory) is var version && version > referenceVersion;

    private static Version Version(string sdkPath)
    {
        var version = FileVersionInfo.GetVersionInfo(Path.Combine(sdkPath, "dotnet.dll"));
        return new Version(version.FileMajorPart, version.FileMinorPart, version.FileBuildPart, version.FilePrivatePart);
    }
}
