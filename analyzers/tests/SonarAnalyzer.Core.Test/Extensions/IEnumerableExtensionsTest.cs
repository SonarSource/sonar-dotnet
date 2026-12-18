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
using Microsoft.CodeAnalysis.Text;

#pragma warning disable SA1122 // Use string.Empty for empty strings

namespace SonarAnalyzer.Core.Test.Extensions;

[TestClass]
public class IEnumerableExtensionsTest
{
    public TestContext TestContext { get; set; }

    [TestMethod]
    public void TestAreEqual_01()
    {
        var c1 = new List<int> { 1, 2, 3 };
        var c2 = new List<string> { "1", "2", "3" };

        c1.Equals(c2, (e1, e2) => e1.ToString() == e2).Should().BeTrue();
    }

    [TestMethod]
    public void TestAreEqual_02()
    {
        var c1 = new List<int> { 1, 2 };
        var c2 = new List<string> { "1", "2", "3" };

        c1.Equals(c2, (e1, e2) => e1.ToString() == e2).Should().BeFalse();
    }

    [TestMethod]
    public void TestAreEqual_03()
    {
        var c1 = new List<int> { 1, 2, 3 };
        var c2 = new List<string> { "1", "2" };

        c1.Equals(c2, (e1, e2) => e1.ToString() == e2).Should().BeFalse();
    }

    [TestMethod]
    public void TestAreEqual_04()
    {
        var c1 = new List<int>();
        var c2 = new List<string> { "1", "2" };

        c1.Equals(c2, (e1, e2) => e1.ToString() == e2).Should().BeFalse();
    }

    [TestMethod]
    public void TestAreEqual_05()
    {
        var c1 = new List<int> { 1 };
        var c2 = new List<string>();

        c1.Equals(c2, (e1, e2) => e1.ToString() == e2).Should().BeFalse();
    }

    [TestMethod]
    public void TestAreEqual_06()
    {
        var c1 = new List<int>();
        var c2 = new List<string>();

        c1.Equals(c2, (e1, e2) => e1.ToString() == e2).Should().BeTrue();
    }

    [TestMethod]
    public void JoinStr_T_String()
    {
        var lst = new[]
        {
            Tuple.Create(1, "a"),
            Tuple.Create(2, "bb"),
            Tuple.Create(3, "ccc")
        };

        lst.JoinStr(null, x => x.Item2).Should().Be("abbccc");
        lst.JoinStr(", ", x => x.Item2).Should().Be("a, bb, ccc");
        lst.JoinStr(" ", x => x.Item2 + "!").Should().Be("a! bb! ccc!");
        lst.JoinStr("; ", x => x.Item1 + ":" + x.Item2).Should().Be("1:a; 2:bb; 3:ccc");
    }

    [TestMethod]
    public void JoinStr_T_Int()
    {
        var lst = new[]
        {
            Tuple.Create(1, "a"),
            Tuple.Create(2, "bb"),
            Tuple.Create(3, "ccc")
        };

        lst.JoinStr(", ", x => x.Item1).Should().Be("1, 2, 3");
        lst.JoinStr(null, x => x.Item1 + 10).Should().Be("111213");
    }

    [TestMethod]
    public void JoinStr_String()
    {
        Array.Empty<string>().JoinStr(", ").Should().Be("");
        new[] { "a" }.JoinStr(", ").Should().Be("a");
        new[] { "a", "bb", "ccc" }.JoinStr(", ").Should().Be("a, bb, ccc");
        new[] { "a", "bb", "ccc" }.JoinStr(null).Should().Be("abbccc");
    }

    [TestMethod]
    public void JoinStr_Int()
    {
        Array.Empty<int>().JoinStr(", ").Should().Be("");
        new[] { 1 }.JoinStr(", ").Should().Be("1");
        new[] { 1, 22, 333 }.JoinStr(", ").Should().Be("1, 22, 333");
        new[] { 1, 22, 333 }.JoinStr(null).Should().Be("122333");
    }

    [TestMethod]
    public void JoinNonEmpty()
    {
        Array.Empty<string>().JoinNonEmpty(", ").Should().Be("");
        new[] { "a" }.JoinNonEmpty(", ").Should().Be("a");
        new[] { "a", "bb", "ccc" }.JoinNonEmpty(", ").Should().Be("a, bb, ccc");
        new[] { "a", "bb", "ccc" }.JoinNonEmpty(null).Should().Be("abbccc");
        new[] { "a", "bb", "ccc" }.JoinNonEmpty("").Should().Be("abbccc");
        new[] { null, "a", "b" }.JoinNonEmpty(".").Should().Be("a.b");
        new[] { "a", null, "b" }.JoinNonEmpty(".").Should().Be("a.b");
        new[] { "a", "b", null }.JoinNonEmpty(".").Should().Be("a.b");
        new string[] { null, null, null }.JoinNonEmpty(".").Should().Be("");
        new string[] { "", "", "" }.JoinNonEmpty(".").Should().Be("");
        new string[] { "", "\t", " " }.JoinNonEmpty(".").Should().Be("");
        new string[] { "a", "\t", "b" }.JoinNonEmpty(".").Should().Be("a.b");
    }

    [TestMethod]
    public void WhereNotNull_Class()
    {
        var instance = new object();
        Array.Empty<object>().WhereNotNull().Should().BeEmpty();
        new object[] { null, null, null }.WhereNotNull().Should().BeEmpty();
        new object[] { 1, "a", instance }.WhereNotNull().Should().BeEquivalentTo([1, "a", instance]);
        new object[] { 1, "a", null }.WhereNotNull().Should().BeEquivalentTo(new object[] { 1, "a" });
    }

    [TestMethod]
    public void WhereNotNull_NullableStruct()
    {
        Array.Empty<StructType?>().WhereNotNull().Should().BeEmpty();
        new StructType?[] { null, null, null }.WhereNotNull().Should().BeEmpty();
        new StructType?[] { new StructType(1), new StructType(2), new StructType(3) }
                          .WhereNotNull().Should().BeEquivalentTo(new object[] { new StructType(1), new StructType(2), new StructType(3) });
        new StructType?[] { new StructType(1), new StructType(2), null }.WhereNotNull().Should().BeEquivalentTo(new object[] { new StructType(1), new StructType(2) });
    }

    [TestMethod]
    public void MinByOrDefault_ReturnsElementWithSmallestKey() =>
        new[] { "ccc", "a", "bb" }.MinByOrDefault(x => x.Length).Should().Be("a");

    [TestMethod]
    public void MinByOrDefault_TiesReturnFirstEncountered()
    {
        var lst = new[] { Tuple.Create(1, "first"), Tuple.Create(1, "second"), Tuple.Create(2, "third") };
        lst.MinByOrDefault(x => x.Item1).Should().Be(lst[0]);
    }

    [TestMethod]
    public void MinByOrDefault_EmptySequence_ReturnsDefault()
    {
        Array.Empty<string>().MinByOrDefault(x => x.Length).Should().BeNull();
        Array.Empty<int>().MinByOrDefault(x => x).Should().Be(0);
    }

    [TestMethod]
    public void MinByOrDefault_CustomComparer_ReversesOrdering() =>
        new[] { 1, 3, 2 }.MinByOrDefault(x => x, Comparer<int>.Create((a, b) => b.CompareTo(a))).Should().Be(3);

    [TestMethod]
    public void JoinAndNull() =>
        ((object[])null).JoinAnd().Should().Be(string.Empty);

    [TestMethod]
    [DataRow("")] // empty collection
    [DataRow("", null)]
    [DataRow("", "")]
    [DataRow("", "", "")]
    [DataRow("", "", " ", "\t", null)]
    [DataRow("a", "a")]
    [DataRow("a and b", "a", "b")]
    [DataRow("a and b", "a", null, "b")]
    [DataRow("a, b, and c", "a", "b", "c")]
    [DataRow("a, b, and c", "a", null, "b", "", "c")]
    public void JoinAndStrings(string expected, params string[] collection) =>
        collection.JoinAnd().Should().Be(expected);

    [TestMethod]
    [DataRow("")] // Empty collection
    [DataRow("0", 0)]
    [DataRow("0 and 1", 0, 1)]
    [DataRow("0, 1, and 2", 0, 1, 2)]
    [DataRow("1000", 1000)]
    public void JoinAndInts(string expected, params int[] collection) =>
        collection.JoinAnd().Should().Be(expected);

    [TestMethod]
    [DataRow("")] // Empty collection
    [DataRow("08/30/2022 12:29:11", "2022-08-30T12:29:11")]
    [DataRow("08/30/2022 12:29:11 and 12/24/2022 16:00:00", "2022-08-30T12:29:11", "2022-12-24T16:00:00")]
    [DataRow("08/30/2022 12:29:11, 12/24/2022 16:00:00, and 12/31/2022 00:00:00", "2022-08-30T12:29:11", "2022-12-24T16:00:00", "2022-12-31T00:00:00")]
    public void JoinAndDateTime(string expected, params string[] collection)
    {
        using var scope = new CurrentCultureScope();
        collection.Select(x => DateTime.Parse(x)).JoinAnd().Should().Be(expected);
    }

    [TestMethod]
    public void JoinAndMixedClasses()
    {
        var collection = new Exception[]
        {
            new IndexOutOfRangeException("IndexOutOfRangeMessage"),
            new InvalidOperationException("OperationMessage"),
            null,
            new NotSupportedException("NotSupportedMessage"),
        };
        var result = collection.JoinAnd();
        result.Should().Be("System.IndexOutOfRangeException: IndexOutOfRangeMessage, System.InvalidOperationException: OperationMessage, and System.NotSupportedException: NotSupportedMessage");
    }

    [TestMethod]
    public void ToSecondary_NullMessage()
    {
        var code = "public class C {}";
        List<Location> locations =
        [
            Location.Create(CSharpSyntaxTree.ParseText(code, cancellationToken: TestContext.CancellationToken), TextSpan.FromBounds(0, 6)),
            Location.Create(CSharpSyntaxTree.ParseText(code, cancellationToken: TestContext.CancellationToken), TextSpan.FromBounds(7, 12)),
            Location.Create(CSharpSyntaxTree.ParseText(code, cancellationToken: TestContext.CancellationToken), TextSpan.FromBounds(13, 14))
        ];

        var secondaryLocations = locations.ToSecondary(null);

        secondaryLocations.Should().NotBeEmpty()
            .And.HaveCount(3)
            .And.AllSatisfy(x => x.Message.Should().BeNull());
    }

    [TestMethod]
    [DataRow(null)]
    [DataRow([])]
    public void ToSecondary_MessageArgs(string[] messageArgs)
    {
        var code = "public class C {}";
        List<Location> locations =
        [
            Location.Create(CSharpSyntaxTree.ParseText(code, cancellationToken: TestContext.CancellationToken), TextSpan.FromBounds(0, 6)),
            Location.Create(CSharpSyntaxTree.ParseText(code, cancellationToken: TestContext.CancellationToken), TextSpan.FromBounds(7, 12)),
            Location.Create(CSharpSyntaxTree.ParseText(code, cancellationToken: TestContext.CancellationToken), TextSpan.FromBounds(13, 14))
        ];

        var secondaryLocations = locations.ToSecondary("Message", messageArgs);

        secondaryLocations.Should().NotBeEmpty()
            .And.HaveCount(3)
            .And.AllSatisfy(x => x.Message.Should().Be("Message"));
    }

    [TestMethod]
    [DataRow("Message {0}", "42")]
    [DataRow("{1} Message {0} ", "42", "21")]
    public void ToSecondary_MessageFormat(string format, params string[] messageArgs)
    {
        var code = "public class C {}";
        List<Location> locations =
        [
            Location.Create(CSharpSyntaxTree.ParseText(code, cancellationToken: TestContext.CancellationToken), TextSpan.FromBounds(0, 6)),
            Location.Create(CSharpSyntaxTree.ParseText(code, cancellationToken: TestContext.CancellationToken), TextSpan.FromBounds(7, 12)),
            Location.Create(CSharpSyntaxTree.ParseText(code, cancellationToken: TestContext.CancellationToken), TextSpan.FromBounds(13, 14))
        ];

        var secondaryLocations = locations.ToSecondary(format, messageArgs);

        secondaryLocations.Should().NotBeEmpty()
            .And.HaveCount(3)
            .And.AllSatisfy(x => x.Message.Should().Be(string.Format(format, messageArgs)));
    }

    [TestMethod]
    public void ToSecondarySecondary_SyntaxNode_NullMessage()
    {
        List<SyntaxNode> nodes =
        [
            TestCompiler.NodeBetweenMarkersCS("$$public$$ class C {}").Node,
            TestCompiler.NodeBetweenMarkersCS("public $$class$$ C {}").Node,
            TestCompiler.NodeBetweenMarkersCS("public class $$C$$ {}").Node,
        ];

        var secondaryLocations = nodes.ToSecondaryLocations(null);

        secondaryLocations.Should().NotBeEmpty()
            .And.HaveCount(3)
            .And.AllSatisfy(x => x.Message.Should().BeNull());
    }

    [TestMethod]
    [DataRow(null)]
    [DataRow([])]
    public void ToSecondarySecondary_SyntaxNode_MessageArgs(string[] messageArgs)
    {
        List<SyntaxNode> nodes =
        [
            TestCompiler.NodeBetweenMarkersCS("$$public$$ class C {}").Node,
            TestCompiler.NodeBetweenMarkersCS("public $$class$$ C {}").Node,
            TestCompiler.NodeBetweenMarkersCS("public class $$C$$ {}").Node,
        ];

        var secondaryLocations = nodes.ToSecondaryLocations("Message", messageArgs);

        secondaryLocations.Should().NotBeEmpty()
            .And.HaveCount(3)
            .And.AllSatisfy(x => x.Message.Should().Be("Message"));
    }

    [TestMethod]
    [DataRow("Message {0}", "42")]
    [DataRow("{1} Message {0} ", "42", "21")]
    public void ToSecondarySecondary_SyntaxNode_MessageFormat(string format, params string[] messageArgs)
    {
        List<SyntaxNode> nodes =
        [
            TestCompiler.NodeBetweenMarkersCS("$$public$$ class C {}").Node,
            TestCompiler.NodeBetweenMarkersCS("public $$class$$ C {}").Node,
            TestCompiler.NodeBetweenMarkersCS("public class $$C$$ {}").Node,
        ];

        var secondaryLocations = nodes.ToSecondaryLocations(format, messageArgs);

        secondaryLocations.Should().NotBeEmpty()
            .And.HaveCount(3)
            .And.AllSatisfy(x => x.Message.Should().Be(string.Format(format, messageArgs)));
    }

    [TestMethod]
    public void ToSecondarySecondary_SyntaxToken_NullMessage()
    {
        List<SyntaxToken> nodes =
        [
            TestCompiler.TokenBetweenMarkersCS("$$public$$ class C {}").Token,
            TestCompiler.TokenBetweenMarkersCS("public $$class$$ C {}").Token,
            TestCompiler.TokenBetweenMarkersCS("public class $$C$$ {}").Token,
        ];

        var secondaryLocations = nodes.ToSecondaryLocations(null);

        secondaryLocations.Should().NotBeEmpty()
            .And.HaveCount(3)
            .And.AllSatisfy(x => x.Message.Should().BeNull());
    }

    [TestMethod]
    [DataRow(null)]
    [DataRow([])]
    public void ToSecondarySecondary_SyntaxToken_MessageArgs(string[] messageArgs)
    {
        List<SyntaxToken> nodes =
        [
            TestCompiler.TokenBetweenMarkersCS("$$public$$ class C {}").Token,
            TestCompiler.TokenBetweenMarkersCS("public $$class$$ C {}").Token,
            TestCompiler.TokenBetweenMarkersCS("public class $$C$$ {}").Token,
        ];

        var secondaryLocations = nodes.ToSecondaryLocations("Message", messageArgs);

        secondaryLocations.Should().NotBeEmpty()
            .And.HaveCount(3)
            .And.AllSatisfy(x => x.Message.Should().Be("Message"));
    }

    [TestMethod]
    [DataRow("Message {0}", "42")]
    [DataRow("{1} Message {0} ", "42", "21")]
    public void ToSecondarySecondary_SyntaxToken_MessageFormat(string format, params string[] messageArgs)
    {
        List<SyntaxToken> nodes =
        [
            TestCompiler.TokenBetweenMarkersCS("$$public$$ class C {}").Token,
            TestCompiler.TokenBetweenMarkersCS("public $$class$$ C {}").Token,
            TestCompiler.TokenBetweenMarkersCS("public class $$C$$ {}").Token,
        ];

        var secondaryLocations = nodes.ToSecondaryLocations(format, messageArgs);

        secondaryLocations.Should().NotBeEmpty()
            .And.HaveCount(3)
            .And.AllSatisfy(x => x.Message.Should().Be(string.Format(format, messageArgs)));
    }

    private struct StructType
    {
        private readonly int count;

        public StructType(int count)
        {
            this.count = count;
        }
    }
}

#pragma warning restore SA1122 // Use string.Empty for empty strings
