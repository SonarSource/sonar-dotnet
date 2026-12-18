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

using Microsoft.CodeAnalysis.CodeFixes;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Microsoft.CodeAnalysis.Text;

namespace SonarAnalyzer.Core.AnalysisContext.Test;

[TestClass]
public class SonarCodeFixContextTest
{
    public TestContext TestContext { get; set; }

    [TestMethod]
    public async Task SonarCodeFixContext_Properties_ReturnRoslynCodeFixContextProperties()
    {
        var document = CreateProject().FindDocument("MyFile.cs");
        var tree = await document.GetSyntaxTreeAsync(TestContext.CancellationToken);
        var literal = tree.GetRoot(TestContext.CancellationToken).DescendantNodesAndSelf().OfType<LiteralExpressionSyntax>().Single();
        var cancel = new CancellationToken(true);
        var diagnostic = Diagnostic.Create(new DiagnosticDescriptor("1", "title", "format", "category", DiagnosticSeverity.Hidden, false), literal.GetLocation());
        var sonarCodefix = new SonarCodeFixContext(new CodeFixContext(document, diagnostic, (_, _) => { }, cancel));

        sonarCodefix.Cancel.Should().Be(cancel);
        sonarCodefix.Document.Should().Be(document);
        sonarCodefix.Diagnostics.Should().Contain(diagnostic);
        sonarCodefix.Span.Should().Be(new TextSpan(18, 13));
    }

    [TestMethod]
    public void SonarCodeFixContext_RegisterDocumentCodeFix_CodeFixRegistered()
    {
        var isActionRegistered = false;
        var document = CreateProject().FindDocument("MyFile.cs");
        var diagnostic = Diagnostic.Create(new DiagnosticDescriptor("1", "title", "format", "category", DiagnosticSeverity.Hidden, false), Location.None);
        var sonarCodefix = new SonarCodeFixContext(new CodeFixContext(document, diagnostic, (_, _) => isActionRegistered = true, CancellationToken.None));
        sonarCodefix.RegisterCodeFix("Title", _ => Task.FromResult(document), [diagnostic]);

        isActionRegistered.Should().BeTrue();
    }

    [TestMethod]
    public void SonarCodeFixContext_RegisterSolutionCodeFix_CodeFixRegistered()
    {
        var isActionRegistered = false;
        var document = CreateProject().FindDocument("MyFile.cs");
        var diagnostic = Diagnostic.Create(new DiagnosticDescriptor("1", "title", "format", "category", DiagnosticSeverity.Hidden, false), Location.None);
        var sonarCodefix = new SonarCodeFixContext(new CodeFixContext(document, diagnostic, (_, _) => isActionRegistered = true, CancellationToken.None));
        sonarCodefix.RegisterCodeFix("Title", _ => Task.FromResult(new AdhocWorkspace().CurrentSolution), [diagnostic]);

        isActionRegistered.Should().BeTrue();
    }

    private static ProjectBuilder CreateProject() =>
        SolutionBuilder.Create()
            .AddProject(AnalyzerLanguage.CSharp)
            .AddSnippet(@"Console.WriteLine(""Hello World"")", "MyFile.cs");
}
