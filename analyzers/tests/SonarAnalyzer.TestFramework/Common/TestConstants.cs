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

namespace SonarAnalyzer.TestFramework.Common;

public static class TestConstants
{
    public const string NuGetLatestVersion = "LATEST";
    public const string DotNetCore220Version = "2.2.0";
    public const string WindowsLineEnding = "\r\n";
    public const string UnixLineEnding = "\n";
    public static readonly string SdkPath = Path.Combine(DotNetPath, "sdk");
    public static readonly string AspNetCorePath = Path.Combine(DotNetPath, "shared", "Microsoft.AspNetCore.App");
    public static readonly string WindowsDesktopPath = Path.Combine(DotNetPath, "shared", "Microsoft.WindowsDesktop.App");

#if NETFRAMEWORK
    private static string DotNetPath => Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ProgramFiles), "dotnet");
#else
    private static string DotNetPath => Path.GetFullPath(Path.Combine(Path.GetDirectoryName(typeof(object).Assembly.Location), "..", "..", ".."));
#endif
}
