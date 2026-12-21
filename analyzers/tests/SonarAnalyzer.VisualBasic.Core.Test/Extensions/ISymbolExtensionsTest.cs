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

using ISymbolExtensionsVB = SonarAnalyzer.VisualBasic.Core.Extensions.ISymbolExtensions;

namespace SonarAnalyzer.Test.Extensions;

[TestClass]
public class ISymbolExtensionsTest
{
    public TestContext TestContext { get; set; }

    [TestMethod]
    public void GetDescendantNodes_ForNullSourceTree_ReturnsEmpty() =>
        ISymbolExtensionsVB.GetDescendantNodes(Location.None, SyntaxFactory.ModifiedIdentifier("a")).Should().BeEmpty();

    [TestMethod]
    public void GetDescendantNodes_ForDifferentSyntaxTrees_ReturnsEmpty()
    {
        var first = SyntaxFactory.ParseSyntaxTree("Dim a As String", cancellationToken: TestContext.CancellationToken);
        var identifier = first.Single<ModifiedIdentifierSyntax>();

        var second = SyntaxFactory.ParseSyntaxTree("Dim a As String", cancellationToken: TestContext.CancellationToken);
        ISymbolExtensionsVB.GetDescendantNodes(identifier.GetLocation(), second.GetRoot(TestContext.CancellationToken)).Should().BeEmpty();
    }

    [TestMethod]
    public void GetDescendantNodes_ForMissingVariableDeclarator_ReturnsEmpty()
    {
        var tree = SyntaxFactory.ParseSyntaxTree(@"new FileSystemAccessRule(""User"", FileSystemRights.ListDirectory, AccessControlType.Allow)", cancellationToken: TestContext.CancellationToken);
        ISymbolExtensionsVB.GetDescendantNodes(tree.GetRoot(TestContext.CancellationToken).GetLocation(), tree.GetRoot(TestContext.CancellationToken)).Should().BeEmpty();
    }
}
