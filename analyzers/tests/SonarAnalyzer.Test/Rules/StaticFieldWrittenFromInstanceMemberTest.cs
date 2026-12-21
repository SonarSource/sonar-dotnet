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

using Microsoft.CodeAnalysis.CSharp;
using SonarAnalyzer.CSharp.Rules;

namespace SonarAnalyzer.Test.Rules;

[TestClass]
public class StaticFieldWrittenFromInstanceMemberTest
{
    private readonly VerifierBuilder<StaticFieldWrittenFromInstanceMember> builder = new();

    public TestContext TestContext { get; set; }

    [TestMethod]
    public void StaticFieldWrittenFromInstanceMember() =>
        builder.AddPaths("StaticFieldWrittenFromInstanceMember.cs").Verify();

    [TestMethod]
    public void StaticFieldWrittenFromInstanceMember_Latest() =>
        builder.AddPaths("StaticFieldWrittenFromInstanceMember.Latest.cs")
            .WithOptions(LanguageOptions.CSharpLatest)
            .Verify();

    [TestMethod]
    public void StaticFieldWrittenFromInstanceMember_Latest_TopLevelStatements() =>
        builder.AddPaths("StaticFieldWrittenFromInstanceMember.TopLevelStatements.cs")
            .WithOptions(LanguageOptions.CSharpLatest)
            .WithTopLevelStatements()
            .VerifyNoIssues();

    [TestMethod]
    public async Task SecondaryIssueInReferencedCompilation()
    {
        var firstClass = """
            public class Foo
            {
                public static int Count = 0; // Secondary
            }
            """;

        var secondClass = """
            public class Bar
            {
                public int Increment() => Foo.Count++;
            }
            """;

        var analyzers = ImmutableArray<DiagnosticAnalyzer>.Empty.Add(new StaticFieldWrittenFromInstanceMember());
        var firstCompilation = CreateCompilation(CSharpSyntaxTree.ParseText(firstClass, cancellationToken: TestContext.CancellationToken), "First").WithAnalyzers(analyzers).Compilation;
#pragma warning disable T0047 // Simulates a VS project reference: source symbols and locations from another compilation, see sonar-dotnet#5661
#pragma warning disable CS0618 // The CancellationToken overload is obsolete, but TestContext.CancellationToken must be passed (MSTEST0049)
        var secondCompilation = CreateCompilation(CSharpSyntaxTree.ParseText(secondClass, cancellationToken: TestContext.CancellationToken), "Second")
            .AddReferences(firstCompilation.ToMetadataReference())
            .WithAnalyzers(analyzers, options: null, cancellationToken: TestContext.CancellationToken);
#pragma warning restore CS0618
#pragma warning restore T0047

        var result = await secondCompilation.GetAnalyzerDiagnosticsAsync(TestContext.CancellationToken);

        firstCompilation.GetDiagnostics(TestContext.CancellationToken).Should().BeEmpty();
        result.Should().BeEquivalentTo([new { Id = "S2696", AdditionalLocations = Array.Empty<Location>() }]);
        result.Single().GetMessage().Should().StartWith("Make the enclosing instance method 'static' or remove this set on the 'static' field.");
    }

    private static CSharpCompilation CreateCompilation(SyntaxTree tree, string name) =>
        CSharpCompilation
            .Create(name, options: new CSharpCompilationOptions(OutputKind.DynamicallyLinkedLibrary))
            .AddReferences(MetadataReference.CreateFromFile(typeof(string).Assembly.Location))
            .AddSyntaxTrees(tree);
}
