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

namespace SonarAnalyzer.Test.TestFramework.Tests.Common;

[TestClass]
public class TestFilesTest
{
    public TestContext TestContext { get; set; }

    [TestMethod]
    public void TestPath_ThisTestHasArbitraryLongNameSoWeTestTheBranchThatDependsOnVeryLongTestNames_ThisIsAFunctionalName_DoNotGetInspiredExlamationMark_ThisIsNotCleanAtAllExclamationMark()
    {
        var first = TestFiles.TestPath(TestContext, "This is also pretty long file name that will make sure we exceed the maximum reasonable file length 1.txt");
        var second = TestFiles.TestPath(TestContext, "This is also pretty long file name that will make sure we exceed the maximum reasonable file length 2.txt");
        // Deliberately not checking the actual ordinal numbers as they depend
        // on test ordering and whether the test directory was cleaned up before
        // the test run.
        Directory.GetParent(first).Name.Should().StartWith("TooLongTestName.");
        Directory.GetParent(second).Name.Should().StartWith("TooLongTestName.");
        Path.GetDirectoryName(first).Should().NotBe(Path.GetDirectoryName(second));
    }

    [TestMethod]
    public void TestPath_WindowsSeparators_CreateNestedDirectory()
    {
        var path = TestFiles.WriteFile(TestContext, @"TestCases\Nested\File.cs", "content");
        File.ReadAllText(path).Should().Be("content");
        Path.GetFileName(path).Should().Be("File.cs");
        Directory.GetParent(path).Name.Should().Be("Nested");
    }

    [TestMethod]
    [OSCondition(OperatingSystems.Windows)]
    [DataRow(@"C:\", @"C:\", @"\")]
    [DataRow(@"C:\a", @"C:\a\", @"\")]
    [DataRow(@"C:\A", @"C:\a\", @"\")]
    [DataRow(@"C:\a\", @"C:\a", @"")]
    [DataRow(@"C:\", @"C:\b", @"b")]
    [DataRow(@"C:\a", @"C:\b", @"..\b")]
    [DataRow(@"C:\a", @"C:\b\", @"..\b\")]
    [DataRow(@"C:\a\b", @"C:\a", @"..")]
    [DataRow(@"C:\a\b", @"C:\a\", @"..")]
    [DataRow(@"C:\a\b\", @"C:\a", @"..")]
    [DataRow(@"C:\a\b\", @"C:\a\", @"..")]
    [DataRow(@"C:\a\b\c", @"C:\a\b", @"..")]
    [DataRow(@"C:\a\b\c", @"C:\a\b\", @"..")]
    [DataRow(@"C:\a\b\c", @"C:\a", @"..\..")]
    [DataRow(@"C:\a\b\c", @"C:\a\", @"..\..")]
    [DataRow(@"C:\a\b\c\", @"C:\a\b", @"..")]
    [DataRow(@"C:\a\b\c\", @"C:\a\b\", @"..")]
    [DataRow(@"C:\a\b\c\", @"C:\a", @"..\..")]
    [DataRow(@"C:\a\b\c\", @"C:\a\", @"..\..")]
    [DataRow(@"C:\a\", @"C:\b", @"..\b")]
    [DataRow(@"C:\a", @"C:\a\b", @"b")]
    [DataRow(@"C:\a", @"C:\A\b", @"b")]
    [DataRow(@"C:\a", @"C:\b\c", @"..\b\c")]
    [DataRow(@"C:\a\", @"C:\a\b", @"b")]
    [DataRow(@"C:\", @"D:\", @"D:\")]
    [DataRow(@"C:\", @"D:\b", @"D:\b")]
    [DataRow(@"C:\", @"D:\b\", @"D:\b\")]
    [DataRow(@"C:\a", @"D:\b", @"D:\b")]
    [DataRow(@"C:\a\", @"D:\b", @"D:\b")]
    [DataRow(@"C:\ab", @"C:\a", @"..\a")]
    [DataRow(@"C:\a", @"C:\ab", @"..\ab")]
    [DataRow(@"C:\", @"\\LOCALHOST\Share\b", @"\\LOCALHOST\Share\b")]
    [DataRow(@"\\LOCALHOST\Share\a", @"\\LOCALHOST\Share\b", @"..\b")]
    public void GetRelativePath_ValidPaths_ReturnsRelativePath(string relativeTo, string path, string expected) =>
        TestFiles.GetRelativePath(relativeTo, path).Should().Be(expected);

    [TestMethod]
    [OSCondition(OperatingSystems.Linux)]
    [DataRow("/", "/", "/")]
    [DataRow("/a", "/a/", "/")]
    [DataRow("/a/", "/a", "")]
    [DataRow("/", "/b", "/b")]
    [DataRow("/a", "/b", "/b")]
    [DataRow("/home/a", "/home/b", "../b")]
    [DataRow("/home/a", "/home/b/", "../b/")]
    [DataRow("/a/b", "/a", "..")]
    [DataRow("/a", "/a/b", "b")]
    [DataRow("/a", "/a/b/", "b/")]
    [DataRow("/a", "/ab", "/ab")]
    [DataRow("/home/a", "/home/ab", "../ab")]
    [DataRow("/a", "/a/b\\c", "b\\c")]
    public void GetRelativePath_ValidUnixPaths_ReturnsRelativePath(string relativeTo, string path, string expected) =>
        TestFiles.GetRelativePath(relativeTo, path).Should().Be(expected);
}
