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
public class PathsTest
{
    [TestMethod]
    public void Roots_AreLocatedUnderProjectRoot()
    {
        Directory.Exists(Path.Combine(Paths.ProjectRoot, ".github")).Should().BeTrue();
        Paths.AnalyzersRoot.Should().Be(Path.Combine(Paths.ProjectRoot, "analyzers"));
        Paths.TestsRoot.Should().Be(Path.Combine(Paths.ProjectRoot, "analyzers", "tests"));
        Paths.Rspec.Should().Be(Path.Combine(Paths.ProjectRoot, "analyzers", "rspec"));
        Directory.Exists(Paths.TestsRoot).Should().BeTrue();
    }

    [TestMethod]
    public void CurrentTestCases_ReturnsCurrentProjectTestCases() =>
        Paths.CurrentTestCases().Should().Be(Path.Combine(Paths.TestsRoot, "SonarAnalyzer.TestFramework.Test", "TestCases"));
}
