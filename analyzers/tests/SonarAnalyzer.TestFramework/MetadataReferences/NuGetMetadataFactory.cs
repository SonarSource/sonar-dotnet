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

using NuGet.Client;
using NuGet.ContentModel;
using NuGet.Frameworks;
using NuGet.Packaging;
using NuGet.Packaging.Core;
using NuGet.RuntimeModel;
using static NuGet.Frameworks.FrameworkConstants;

namespace SonarAnalyzer.TestFramework.MetadataReferences;

internal static partial class NuGetMetadataFactory
{
    // We use the global NuGet packages folder for storing our packages if the NUGET_PACKAGES environment variable is defined.
    // This is especially helpful on the build agents where the packages are precached: nothing has to be downloaded and extracted.
    private static readonly string PackagesFolder;

    // Compile assets are selected the way NuGet restore does it: nearest compatible TFM, ref/ wins over lib/. A "_._" placeholder means "no compile assets".
    // Source of truth: NuGet.Client ManagedCodeConventions and LockFileUtils.
    // Fallback list like AssetTargetFallback: the first target with compatible assets wins, none throws (NU1202 in NuGet).
    // netstandard first on purpose: test compilations don't use the host TFM, so the host's own assets can clash (e.g. Shouldly or MSTest net9.0).
    // Becomes a single target once the verifier compiles against a given TFM (NET-5307).
#if NETFRAMEWORK
    private static readonly NuGetFramework[] Targets = [CommonFrameworks.NetStandard20, CommonFrameworks.NetStandard21, CommonFrameworks.Net48, CommonFrameworks.Net11_0];
#else
    private static readonly NuGetFramework[] Targets = [CommonFrameworks.NetStandard20, CommonFrameworks.NetStandard21, CommonFrameworks.Net11_0, CommonFrameworks.Net48];
#endif

    static NuGetMetadataFactory()
    {
        PackagesFolder = Environment.GetEnvironmentVariable("NUGET_PACKAGES") ?? Path.Combine(Paths.AnalyzersRoot, "packages");
        LogMessage($"Using packages from {PackagesFolder}");
    }

    /// <param name="targets">Fallback list, the first target with compatible assets wins. Without targets the default <see cref="Targets"/> apply.
    /// Pass one for packages where the tests need a specific build.</param>
    public static IEnumerable<MetadataReference> Create(string packageId, string packageVersion, params NuGetFramework[] targets) =>
        Create(new Package(packageId, packageVersion), targets.Length == 0 ? Targets : targets);

    private static ImmutableArray<MetadataReference> Create(Package package, NuGetFramework[] targets)
    {
        var packageDir = package.EnsureInstalled();
        var paths = SelectCompileAssets(packageDir, targets)
            ?? throw new InvalidOperationException($"No compile assets compatible with any of [{string.Join(", ", targets.Select(x => x.GetShortFolderName()))}] were found in {packageDir}.");
        foreach (var path in paths)
        {
            LogMessage("File: " + path);
        }
        return [.. paths.Select(x => MetadataReference.CreateFromFile(x))];
    }

    // Returns null if no target has a matching group (NuGet reports that as NU1202 in its compatibility check, GetLockFileItems itself returns an empty list),
    // or if the best group only holds the "_._" placeholder ("no compile assets" for NuGet). The test framework cannot use such a package, so it fails instead of silently adding nothing.
    // Modeled after LockFileUtils.CreateLockFileTargetLibrary (the "Compile" part) and LockFileUtils.GetLockFileItems, which tries the criteria sets in order.
    private static ImmutableArray<string>? SelectCompileAssets(string packageDir, NuGetFramework[] targets)
    {
        // PackageFolderReader lists the extracted files as package-relative paths with forward slashes, the way ContentItemCollection.Load expects them.
        using var reader = new PackageFolderReader(packageDir);
        var conventions = new ManagedCodeConventions(new RuntimeGraph());
        var collection = new ContentItemCollection();
        collection.Load(reader.GetFiles());
        var group = targets
            // ref takes precedence over lib (same comment and pattern order as in LockFileUtils.CreateLockFileTargetLibrary)
            .Select(x => collection.FindBestItemGroup(conventions.Criteria.ForFramework(x), conventions.Patterns.CompileRefAssemblies, conventions.Patterns.CompileLibAssemblies))
            .FirstOrDefault(x => x is not null);
        // Same "_._" check as LockFileUtils.GroupHasNonEmptyItems. NuGet keeps the placeholder item in the lock file, we drop it and treat a group without other items as not found.
        var assets = group?.Items
            .Where(x => !x.Path.EndsWith(PackagingCoreConstants.ForwardSlashEmptyFolder, StringComparison.Ordinal))
            .Select(x => Path.GetFullPath(Path.Combine(packageDir, x.Path)))
            .ToImmutableArray();
        return assets is { IsEmpty: false } ? assets : null;
    }

    private static void LogMessage(string message) =>
        Console.WriteLine($"Test setup: {message}");
}
