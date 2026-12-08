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

namespace SonarAnalyzer.VisualBasic.Core.Syntax.Utilities.Test;

[TestClass]
public class SafeVisualBasicSyntaxWalkerTest
{
    public TestContext TestContext { get; set; }

    [TestMethod]
    public void GivenSyntaxNodeWithReasonableDepth_SafeVisit_ReturnsTrue() =>
        new Walker().SafeVisit(SyntaxFactory.ParseSyntaxTree("Public Function Main(Arg as Boolean) As Boolean").GetRoot()).Should().BeTrue();

    [TestMethod]
    public void GivenVisitThrowsInsufficientExecutionStack_SafeVisit_ReturnsFalse() =>
        new ThrowingWalker().SafeVisit(SyntaxFactory.ParseExpression("sentinel")).Should().BeFalse();

    [TestMethod]
    public void GivenSyntaxNodeWithHighDepth_SafeVisit_ReturnsFalse()
    {
        var longExpression = Enumerable.Repeat("AndAlso Arg", 7000).JoinStr(" ");
        var code = $"""
            Public Class Sample
                Public Function Main(Arg as Boolean) As Boolean
                    Return Arg {longExpression}
                End Function
            End Class
            """;

        var root = VisualBasicSyntaxTree.ParseText(code, cancellationToken: TestContext.CancellationToken).GetCompilationUnitRoot();
        // The test thread's stack size depends on the environment, so walk on a thread with a small fixed stack to exhaust it on every OS.
        FixedStackThread.Run(() => new Walker().SafeVisit(root)).Should().BeFalse();
    }

    private class Walker : SafeVisualBasicSyntaxWalker { }

    private sealed class ThrowingWalker : Walker
    {
        public override void VisitIdentifierName(IdentifierNameSyntax node) =>
            throw new InsufficientExecutionStackException();
    }
}
