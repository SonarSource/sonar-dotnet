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

namespace SonarAnalyzer.CSharp.Core.Test.Syntax.Utilities;

[TestClass]
public class SafeCSharpSyntaxWalkerTest
{
    public TestContext TestContext { get; set; }

    [TestMethod]
    public void GivenSyntaxNodeWithReasonableDepth_SafeVisit_ReturnsTrue() =>
        new Walker().SafeVisit(SyntaxFactory.ParseSyntaxTree("void Method() { }", cancellationToken: TestContext.CancellationToken).GetRoot(TestContext.CancellationToken)).Should().BeTrue();

    [TestMethod]
    public void GivenVisitThrowsInsufficientExecutionStack_SafeVisit_ReturnsFalse() =>
        new ThrowingWalker().SafeVisit(SyntaxFactory.ParseExpression("sentinel")).Should().BeFalse();

    [TestMethod]
    public void GivenSyntaxNodeWithHighDepth_SafeVisit_ReturnsFalse()
    {
        var method = SyntaxFactory.MethodDeclaration(SyntaxFactory.PredefinedType(SyntaxFactory.Token(SyntaxKind.VoidKeyword)), "Method");

        var condition = SyntaxFactory.BinaryExpression(SyntaxKind.NotEqualsExpression,
                                                       SyntaxFactory.LiteralExpression(SyntaxKind.StringLiteralExpression, SyntaxFactory.Literal("a")),
                                                       SyntaxFactory.LiteralExpression(SyntaxKind.StringLiteralExpression, SyntaxFactory.Literal("b")));

        var ifStatement = SyntaxFactory.IfStatement(condition, SyntaxFactory.Block());

        var node = ifStatement;
        for (var index = 0; index < 5000; index++)
        {
            node = SyntaxFactory.IfStatement(condition, SyntaxFactory.Block().AddStatements(node));
        }

        method = method.AddBodyStatements(node);

        // The test thread's stack size depends on the environment, so walk on a thread with a small fixed stack to exhaust it on every OS.
        FixedStackThread.Run(() => new Walker().SafeVisit(method)).Should().BeFalse();
    }

    private class Walker : SafeCSharpSyntaxWalker { }

    private sealed class ThrowingWalker : Walker
    {
        public override void VisitIdentifierName(IdentifierNameSyntax node) =>
            throw new InsufficientExecutionStackException();
    }
}
