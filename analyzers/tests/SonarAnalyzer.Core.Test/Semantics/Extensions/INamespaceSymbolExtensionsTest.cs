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

using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace SonarAnalyzer.Core.Test.Semantics.Extensions;

[TestClass]
public class INamespaceSymbolExtensionsTest
{
    public TestContext TestContext { get; set; }

    [TestMethod]
    [DataRow("System", "System")]
    [DataRow("System.Collections.Generic", "System.Collections.Generic")]
    // Odd cases but nothing that needs a fix:
    [DataRow("System.Collections.Generic", "System..Collections..Generic")]
    [DataRow("System.Collections.Generic", ".System.Collections.Generic.")]
    public void Is_ValidNameSpaces(string code, string test)
    {
        var snippet = $"""
            using {code};
            """;
        var (tree, model) = TestCompiler.CompileCS(snippet);
        var name = tree.GetRoot(TestContext.CancellationToken).DescendantNodes().OfType<UsingDirectiveSyntax>().Single().Name;
        var symbol = model.GetSymbolInfo(name, TestContext.CancellationToken).Symbol;
        var ns = symbol.Should().BeAssignableTo<INamespaceSymbol>().Subject;
        ns.Is(test).Should().BeTrue();
    }

    [TestMethod]
    [DataRow("", true)]
    [DataRow("System", false)]
    public void Is_Global(string test, bool expected)
    {
        var snippet = """
            using System;
            """;
        var (tree, model) = TestCompiler.CompileCS(snippet);
        var name = tree.GetRoot(TestContext.CancellationToken).DescendantNodes().OfType<UsingDirectiveSyntax>().Single().Name;
        var symbol = model.GetSymbolInfo(name, TestContext.CancellationToken).Symbol;
        var ns = symbol.Should().BeAssignableTo<INamespaceSymbol>().Subject;
        var globalNs = ns.ContainingNamespace;
        globalNs.IsGlobalNamespace.Should().BeTrue();
        globalNs.Is(test).Should().Be(expected);
    }

    [TestMethod]
    [DataRow("System", "Microsoft")]
    [DataRow("System", "System.Collections")]
    [DataRow("System.Collections", "System")]
    [DataRow("System.Collections", "Collections")]
    [DataRow("System.Collections", "System.Collections.Generic")]
    [DataRow("System.Collections", "Collections.Generic")]
    [DataRow("System.Collections.Generic", "System.Collections")]
    [DataRow("System.Collections.Generic", "Generic")]
    [DataRow("System.Collections.Generic", "")]
    [DataRow("System.Collections.Generic", "global::System.Collections.Generic")]
    [DataRow("System.Collections.Generic", "global.System.Collections.Generic")]
    public void Is_InvalidNameSpaces(string code, string test)
    {
        var snippet = $"""
            using {code};
            """;
        var (tree, model) = TestCompiler.CompileCS(snippet);
        var name = tree.GetRoot(TestContext.CancellationToken).DescendantNodes().OfType<UsingDirectiveSyntax>().Single().Name;
        var symbol = model.GetSymbolInfo(name, TestContext.CancellationToken).Symbol;
        var ns = symbol.Should().BeAssignableTo<INamespaceSymbol>().Subject;
        ns.Is(test).Should().BeFalse();
    }

    [TestMethod]
    public void Is_ThrowsArgumentNullExceptionForName()
    {
        var snippet = """
            using System;
            """;
        var (tree, model) = TestCompiler.CompileCS(snippet);
        var name = tree.GetRoot(TestContext.CancellationToken).DescendantNodes().OfType<UsingDirectiveSyntax>().Single().Name;
        var symbol = model.GetSymbolInfo(name, TestContext.CancellationToken).Symbol;
        var ns = symbol.Should().BeAssignableTo<INamespaceSymbol>().Subject;
        var action = () => ns.Is(null);
        action.Should().Throw<ArgumentNullException>().WithMessage("*name*");
    }

    [TestMethod]
    [DataRow("")]
    [DataRow("System")]
    [DataRow("System.Collection")]
    public void Is_ReturnsFalseForNullSymbol(string nameSpace)
    {
        INamespaceSymbol ns = null;
        ns.Is(nameSpace).Should().BeFalse();
    }

    [TestMethod]
    public void GetAllNamedTypesForNamespace_WhenSymbolIsNull_ReturnsEmpty() =>
        ((INamespaceSymbol)null).AllNamedTypes.Should().BeEmpty();

    [TestMethod]
    public void Symbol_GetSelfAndBaseTypes()
    {
        var snippet = new SnippetCompiler("""
            public class Base { }
            public class Derived : Base { }
            """);
        var objectType = snippet.TypeByMetadataName("System.Object");
        var baseTypes = objectType.SelfAndBaseTypes.ToList();
        baseTypes.Should().ContainSingle();
        baseTypes.Should().HaveElementAt(0, objectType);

        var derivedType = snippet.DeclaredSymbol<INamedTypeSymbol>("Derived");
        baseTypes = derivedType.SelfAndBaseTypes.ToList();
        baseTypes.Should().HaveCount(3);
        baseTypes.Should().HaveElementAt(0, derivedType);
        baseTypes.Should().HaveElementAt(1, snippet.DeclaredSymbol<INamedTypeSymbol>("Base"));
        baseTypes.Should().HaveElementAt(2, objectType);
    }

    [TestMethod]
    public void Symbol_GetAllNamedTypes_Type()
    {
        var snippet = new SnippetCompiler("""
            public class Outer
            {
                public class Nested
                {
                  public class NestedMore { }
                }
            }
            """);
        var typeSymbol = snippet.DeclaredSymbol<INamedTypeSymbol>("Outer");
        typeSymbol.AllNamedTypes.Should().HaveCount(3);
    }

    [TestMethod]
    public void Symbol_GetAllNamedTypes_Namespace()
    {
        var snippet = new SnippetCompiler("""
            namespace NS
            {
              public class Base
              {
                public class Nested
                {
                  public class NestedMore { }
                }
              }
              public class Derived : Base { }
              public interface IInterface { }
            }
            """);
        var nsSymbol = snippet.NamespaceSymbol("NS");

        nsSymbol.AllNamedTypes.Should().HaveCount(5);
    }
}
