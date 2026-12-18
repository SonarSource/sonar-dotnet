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

namespace SonarAnalyzer.CSharp.Core.Facade.Test;

[TestClass]
public class CSharpFacadeTest
{
    public TestContext TestContext { get; set; }

    [TestMethod]
    public void MethodParameterLookup_ForInvocation()
    {
        var sut = CSharpFacade.Instance;
        var code = """
            public class C
            {
                public int M(int arg) =>
                    M(1);
            }
            """;
        var (tree, model) = TestCompiler.CompileCS(code);
        var root = tree.GetRoot(TestContext.CancellationToken);
        var invocation = root.DescendantNodes().OfType<InvocationExpressionSyntax>().First();
        var method = model.GetDeclaredSymbol(root.DescendantNodes().OfType<MethodDeclarationSyntax>().First(), TestContext.CancellationToken);
        var actual = sut.MethodParameterLookup(invocation, method);
        actual.Should().NotBeNull().And.BeOfType<CSharpMethodParameterLookup>();
    }

    [TestMethod]
    public void MethodParameterLookup_SemanticModelOverload()
    {
        var code = """
            public class C
            {
                public int M(int arg) =>
                    M(1);
            }
            """;
        var (tree, model) = TestCompiler.CompileCS(code);
        var lookup = CSharpFacade.Instance.MethodParameterLookup(tree.GetRoot(TestContext.CancellationToken).DescendantNodes().OfType<InvocationExpressionSyntax>().First(), model);
        lookup.Should().NotBeNull().And.BeOfType<CSharpMethodParameterLookup>();
    }

    [TestMethod]
    public void MethodParameterLookup_ForObjectCreation()
    {
        var sut = CSharpFacade.Instance;
        var code = """
            public class C
            {
                public C(int arg) { }

                public C M() =>
                    new C(1);
            }
            """;
        var (tree, model) = TestCompiler.CompileCS(code);
        var root = tree.GetRoot(TestContext.CancellationToken);
        var creation = root.DescendantNodes().OfType<ObjectCreationExpressionSyntax>().First();
        var constructor = model.GetDeclaredSymbol(root.DescendantNodes().OfType<ConstructorDeclarationSyntax>().First(), TestContext.CancellationToken);
        var actual = sut.MethodParameterLookup(creation, constructor);
        actual.Should().NotBeNull().And.BeOfType<CSharpMethodParameterLookup>();
    }

    [TestMethod]
    public void MethodParameterLookup_ForImplicitObjectCreation()
    {
        var sut = CSharpFacade.Instance;
        var code = """
            public class C
            {
                public C(int arg) { }

                public C M() =>
                    new(1);
            }
            """;
        var (tree, model) = TestCompiler.CompileCS(code);
        var root = tree.GetRoot(TestContext.CancellationToken);
        var creation = root.DescendantNodes().First(x => x.IsKind(SyntaxKindEx.ImplicitObjectCreationExpression));
        var constructor = model.GetDeclaredSymbol(root.DescendantNodes().OfType<ConstructorDeclarationSyntax>().First(), TestContext.CancellationToken);
        var actual = sut.MethodParameterLookup(creation, constructor);
        actual.Should().NotBeNull().And.BeOfType<CSharpMethodParameterLookup>();
    }

    [TestMethod]
    public void MethodParameterLookup_ForArgumentList()
    {
        var sut = CSharpFacade.Instance;
        var code = """
            public class C
            {
                public int M(int arg) =>
                    M(1);
            }
            """;
        var (tree, model) = TestCompiler.CompileCS(code);
        var root = tree.GetRoot(TestContext.CancellationToken);
        var argumentList = root.DescendantNodes().OfType<ArgumentListSyntax>().First();
        var method = model.GetDeclaredSymbol(root.DescendantNodes().OfType<MethodDeclarationSyntax>().First(), TestContext.CancellationToken);
        var actual = () => sut.MethodParameterLookup(argumentList, method);
        actual.Should().Throw<InvalidOperationException>();
    }

    [TestMethod]
    public void MethodParameterLookup_UnsupportedSyntaxKind()
    {
        var sut = CSharpFacade.Instance;
        var code = """
            public class C
            {
                public int M(int arg) =>
                    M(1);
            }
            """;
        var (tree, model) = TestCompiler.CompileCS(code);
        var root = tree.GetRoot(TestContext.CancellationToken);
        var methodDeclaration = root.DescendantNodes().OfType<MethodDeclarationSyntax>().First();
        var method = model.GetDeclaredSymbol(methodDeclaration, TestContext.CancellationToken);
        var actual = () => sut.MethodParameterLookup(methodDeclaration, method); // MethodDeclarationSyntax passed instead of invocation
        actual.Should().Throw<InvalidOperationException>().Which.Message.Should().StartWith("The node of kind MethodDeclaration does not have an ArgumentList.");
    }

    [TestMethod]
    public void MethodParameterLookup_Null()
    {
        var sut = CSharpFacade.Instance;
        var code = """
            public class C
            {
                public int M(int arg) =>
                    M(1);
            }
            """;
        var (tree, model) = TestCompiler.CompileCS(code);
        var root = tree.GetRoot(TestContext.CancellationToken);
        var method = model.GetDeclaredSymbol(root.DescendantNodes().OfType<MethodDeclarationSyntax>().First(), TestContext.CancellationToken);
        var actual = sut.MethodParameterLookup(null, method);
        actual.Should().BeNull();
    }

    [TestMethod]
    public void MethodParameterLookup_Null_SemanticModelOverload()
    {
        var sut = CSharpFacade.Instance;
        var code = """
            public class C
            {
                public int M(int arg) =>
                    M(1);
            }
            """;
        var (_, model) = TestCompiler.CompileCS(code);
        var actual = sut.MethodParameterLookup(null, model);
        actual.Should().BeNull();
    }
}
