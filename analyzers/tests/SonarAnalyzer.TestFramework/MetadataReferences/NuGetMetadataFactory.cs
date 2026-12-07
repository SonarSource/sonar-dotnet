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
using NuGet.Packaging.Core;
using NuGet.RuntimeModel;

namespace SonarAnalyzer.TestFramework.MetadataReferences;

internal static partial class NuGetMetadataFactory
{
    // We use the global nuget cache for storing our packages if the NUGET_PACKAGES environment variable is defined.
    // This is especially helpful on the build agents where the packages are precached
    // (since we don't need to spawn a new process for calling the nuget.exe to install or copy them from global cache)
    private static readonly string PackagesFolder;

    // Compile assets are selected the way NuGet restore does it: nearest compatible TFM, ref/ wins over lib/. A "_._" placeholder means "no compile assets".
    // Source of truth: NuGet.Client ManagedCodeConventions and LockFileUtils.
    // Fallback list like AssetTargetFallback: the first target with compatible assets wins, none throws (NU1202 in NuGet).
    // netstandard first on purpose: test compilations don't use the host TFM, so the host's own assets can clash (e.g. Shouldly or MSTest net9.0).
    // Becomes a single target once the verifier compiles against a given TFM (NET-5307).
#if NETFRAMEWORK
    private static readonly NuGetFramework[] Targets = new[] { "netstandard2.0", "netstandard2.1", "net48", "net11.0" }.Select(NuGetFramework.Parse).ToArray();
#else
    private static readonly NuGetFramework[] Targets = new[] { "netstandard2.0", "netstandard2.1", "net11.0", "net48" }.Select(NuGetFramework.Parse).ToArray();
#endif

    static NuGetMetadataFactory()
    {
        PackagesFolder = Environment.GetEnvironmentVariable("NUGET_PACKAGES") ?? Path.Combine(Paths.AnalyzersRoot, "packages");
        LogMessage($"Using packages from {PackagesFolder}");
    }

    /// <param name="dllDirectory">Name of the directory containing DLL files inside *.nupgk/lib/{dllDirectory}/ or *.nupgk/runtimes/{runtime}/lib/{dllDirectory}/ folder.
    /// This directory name represents target framework in most cases.</param>
    public static IEnumerable<MetadataReference> Create(string packageId, string packageVersion, string runtime, string dllDirectory) =>
        Create(new Package(packageId, packageVersion, runtime), x => Path.GetFileName(Path.GetDirectoryName(x)) == dllDirectory);

    public static IEnumerable<MetadataReference> Create(string packageId, string packageVersion, string runtime = null) =>
        Create(new Package(packageId, packageVersion, runtime), null);

    private static ImmutableArray<MetadataReference> Create(Package package, Func<string, bool> explicitFilter)
    {
        var packageDir = package.EnsureInstalled();
        ImmutableArray<string> files = [.. Directory.GetFiles(packageDir, "*.dll", SearchOption.AllDirectories)];
        ImmutableArray<string> placeholders = [.. Directory.GetFiles(packageDir, PackagingCoreConstants.EmptyFolder, SearchOption.AllDirectories)];
        // An explicit dllDirectory that matches nothing is an error as well: a package that moved its DLLs must not silently end up without references.
        var paths = (explicitFilter is null ? SelectCompileAssets(packageDir, [.. files, .. placeholders]) : SelectExplicit(files, explicitFilter))
            ?? throw new InvalidOperationException(
            $"No compile assets compatible with any of [{string.Join(", ", Targets.Select(x => x.GetShortFolderName()))}] (or the explicit dllDirectory) were found in {packageDir}.");
        foreach (var path in paths)
        {
            LogMessage("File: " + path);
        }
        return [.. paths.Select(x => MetadataReference.CreateFromFile(x))];
    }

    private static ImmutableArray<string>? SelectExplicit(ImmutableArray<string> files, Func<string, bool> explicitFilter) =>
        files.Where(explicitFilter).ToImmutableArray() is { IsEmpty: false } matched ? matched : null;

    // Returns null if no target has a matching group (NuGet reports that as NU1202 in its compatibility check, GetLockFileItems itself returns an empty list),
    // or if the best group only holds the "_._" placeholder ("no compile assets" for NuGet). The test framework cannot use such a package, so it fails instead of silently adding nothing.
    // Modeled after LockFileUtils.CreateLockFileTargetLibrary (the "Compile" part) and LockFileUtils.GetLockFileItems, which tries the criteria sets in order.
    private static ImmutableArray<string>? SelectCompileAssets(string packageDir, ImmutableArray<string> files)
    {
        // ContentItemCollection.Load expects package-relative paths with forward slashes, like the entries of a nupkg.
        var relative = files.Select(x => x.Substring(packageDir.Length).TrimStart(Path.DirectorySeparatorChar).Replace(Path.DirectorySeparatorChar, '/')).ToArray();
        var conventions = new ManagedCodeConventions(new RuntimeGraph());
        var collection = new ContentItemCollection();
        collection.Load(relative);
        var group = Targets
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
