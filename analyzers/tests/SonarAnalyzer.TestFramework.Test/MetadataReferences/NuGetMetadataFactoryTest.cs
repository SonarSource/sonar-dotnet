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

using NuGet.Frameworks;

namespace SonarAnalyzer.Test.TestFramework.Tests.MetadataReferences;

[TestClass]
public class NuGetMetadataFactoryTest
{
    [TestMethod]
    public void EnsureInstalled_InstallsMissingPackage()
    {
        const string id = "PayBySquare.TextGenerator.NET";  // Small package that is not used for other UTs
        const string version = "1.0.0";
        var packagesFolder = Environment.GetEnvironmentVariable("NUGET_PACKAGES") ?? Path.Combine(Paths.AnalyzersRoot, "packages"); // Same as NuGetMetadataFactory.PackagesFolder
        var packageDir = Path.GetFullPath(Path.Combine(packagesFolder, id, "Sonar2." + version, string.Empty));
        // We need to delete the package from local cache to force the factory to always download it. Otherwise, the code would (almost*) never be covered on CI runs.
        if (Directory.Exists(packageDir))
        {
            Directory.Delete(packageDir, true);
        }
        NuGetMetadataFactory.Create(id, version).Should().NotBeEmpty();
        Directory.Exists(packageDir).Should().BeTrue();
        // *Almost, because first run on of the day on a new VM after a release of any LATEST package would randomly mark it as covered.
    }

    [TestMethod]
    public void Create_PrefersRefOverLib() =>
        // lib/netstandard2.0 contains only type forwarders, ref/netstandard2.0 contains the types.
        NuGetMetadataFactory.Create("System.ServiceModel.Primitives", "4.7.0").Select(x => x.Display).Should().OnlyContain(x => x.Contains(Path.Combine("ref", "netstandard2.0") + Path.DirectorySeparatorChar));

    [TestMethod]
    public void Create_ExplicitTarget_SelectsThatBuild()
    {
        // log4net 2.0.8 ships lib/net45-full and lib/netstandard1.3, the default fallback list would pick the latter.
        NuGetMetadataFactory.Create("log4net", "2.0.8", FrameworkConstants.CommonFrameworks.Net45).Select(x => x.Display).Should().OnlyContain(x => x.Contains("net45-full"));
        NuGetMetadataFactory.Create("log4net", "2.0.8").Select(x => x.Display).Should().OnlyContain(x => x.Contains("netstandard1.3"));
    }

    [TestMethod]
    public void Create_ExplicitTargets_FirstWithCompatibleAssetsWins() =>
        // log4net 1.2.10 only ships lib/1.0, lib/1.1 and lib/2.0: nothing for netstandard2.0, so the fallback to net20 is used.
        NuGetMetadataFactory.Create("log4net", "1.2.10", FrameworkConstants.CommonFrameworks.NetStandard20, FrameworkConstants.CommonFrameworks.Net2).Select(x => x.Display).Should().OnlyContain(x => x.Contains(Path.Combine("lib", "2.0")));

    [TestMethod]
    public void Create_ExplicitTargetMatchingNothing_Throws() =>
        ((Action)(() => NuGetMetadataFactory.Create("System.ServiceModel.Primitives", "4.7.0", FrameworkConstants.CommonFrameworks.Net2))).Should().Throw<InvalidOperationException>()
            .WithMessage("No compile assets compatible with any of [net20] were found in *");

    [TestMethod]
    public void Create_PlaceholderOnly_Throws() =>
        // ref/netstandard2.0/_._ hides lib/netstandard2.0/System.Private.ServiceModel.dll, which is runtime only. Nothing to compile against, so the test setup is wrong.
        ((Action)(() => NuGetMetadataFactory.Create("System.Private.ServiceModel", "4.7.0"))).Should().Throw<InvalidOperationException>()
            .WithMessage("No compile assets compatible with any of [netstandard2.0, netstandard2.1, *] were found in *");

    [TestMethod]
    public void Create_FallsBackToFrameworkAssets() =>
        // MicrosoftVisualStudioQualityToolsUnitTestFramework 1.0.2 only ships lib/net40 and lib/net45: nothing for netstandard, so the last default target (net48) selects lib/net45.
        NuGetMetadataFactory.Create("MicrosoftVisualStudioQualityToolsUnitTestFramework", "1.0.2").Select(x => x.Display).Should().ContainSingle().Which.Should().Contain(Path.Combine("lib", "net45") + Path.DirectorySeparatorChar);

    [TestMethod]
    public void Create_UsesOlderNetStandardAssets() =>
        // log4net 2.0.8 has lib/netstandard1.3 as its only netstandard build: netstandard2.0 selects it before the .NET Framework builds.
        NuGetMetadataFactory.Create("log4net", "2.0.8").Select(x => x.Display).Should().ContainSingle().Which.Should().Contain(Path.Combine("lib", "netstandard1.3") + Path.DirectorySeparatorChar);

    [TestMethod]
    public void Create_DllDirectlyUnderLib() =>
        // NUnit 2.6.4 ships lib/nunit.framework.dll without a framework folder.
        NuGetMetadataFactory.Create("NUnit", "2.6.4").Select(x => x.Display).Should().ContainSingle().Which.Should().EndWith(Path.Combine("lib", "nunit.framework.dll"));
}
