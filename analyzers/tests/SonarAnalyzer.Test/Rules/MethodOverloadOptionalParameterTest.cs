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
using Microsoft.CodeAnalysis.CSharp.Syntax;
using SonarAnalyzer.CSharp.Rules;

namespace SonarAnalyzer.Test.Rules;

[TestClass]
public class MethodOverloadOptionalParameterTest
{
    private static readonly string None = string.Empty;

    private readonly VerifierBuilder builder = new VerifierBuilder<MethodOverloadOptionalParameter>();

    // Shorter overload (S), longer overload with the optional parameter (L). DefaultReachable: some call without the optional argument binds to L, so the default is usable.
    // The rule ignores generic constraints for now, so it reports every row. Rows with DefaultReachable=true are FPs, fixed by NET-5397.
    public static IEnumerable<object[]> ConstraintRows =>
    [
        // L accepts nothing that S does not accept: the default is never used
        [None, None, false],
        [None, "class", false],
        [None, "struct", false],
        ["class", "class", false],
        ["class", "class, new()", false],
        ["struct", "unmanaged", false],
        ["IComparable", "struct, IComparable", false],
        ["notnull", None, false],                         // notnull does not take part in overload resolution
        [None, "notnull", false],
        // L accepts types that S does not accept: calls with these types use the default
        ["class", "struct", true],                      // common overload pattern
        ["struct", "class", true],
        ["class", None, true],
        ["struct", None, true],
        ["unmanaged", "struct", true],                  // managed structs
        ["class", "IComparable", true],                 // value types that implement the interface
        ["IComparable", "class", true],                 // classes that do not implement the interface
        ["struct", "IComparable", true],
        ["class, new()", "class", true],                // classes without a parameterless constructor
        ["Exception", "IComparable", true],
        ["IComparable", "Exception", true],
        ["Enum", "Delegate", true],
    ];

    public TestContext TestContext { get; set; }

    // C# 12 lets an "in" parameter take a "ref" argument. Before, InTakesRef(ref v) binds to the "ref" overload and uses the default, so the report is a FP. Accepted tradeoff: the pattern is rare and the helper stays version-agnostic.
    [TestMethod]
    [DataRow(LanguageVersion.CSharp8, true)]
    [DataRow(LanguageVersion.CSharp11, true)]
    [DataRow(LanguageVersion.CSharp12, false)]
    public void MethodOverloadOptionalParameter_InTakesRef(LanguageVersion version, bool isFalsePositive) =>
        builder.AddSnippet($$"""
            public class Overloads
            {
                public void InTakesRef(in int x) { }
                public void InTakesRef(ref int x, int y = 0) { } // Noncompliant{{(isFalsePositive ? " FP" : string.Empty)}}
            }
            """).WithLanguageVersion(version).Verify();

    [TestMethod]
    public void MethodOverloadOptionalParameter() =>
        builder.AddPaths("MethodOverloadOptionalParameter.cs").AddReferences(MetadataReferenceFacade.NetStandard21).WithOptions(LanguageOptions.FromCSharp8).Verify();

    [TestMethod]
    public void MethodOverloadOptionalParameter_CS_Latest() =>
        builder.AddPaths("MethodOverloadOptionalParameter.Latest.cs", "MethodOverloadOptionalParameter.Latest.Partial.cs").WithOptions(LanguageOptions.CSharpLatest).WithoutIdeAnalysisCheck("Roslyn does not run node actions on the implementation of partial properties, indexers, events and constructors in per-document analysis. NET-5179").Verify();

    [TestMethod]
    public void MethodOverloadOptionalParameter_Razor() =>
        builder.AddSnippet(
            """
            @code
            {
                void Print2(string[] messages) { }
                void Print2(string[] messages, string delimiter = "\n") { } // Noncompliant {{This method signature overlaps the one defined on line 3, the default parameter value can't be used.}};
                //                             ^^^^^^^^^^^^^^^^^^^^^^^
            }
            """,
            "SomeRazorFile.razor")
            .WithAdditionalFilePath(AnalysisScaffolding.CreateSonarProjectConfig(TestContext, ProjectType.Product))
            .Verify();

    [TestMethod]
    [DynamicData(nameof(ConstraintRows))]
    public void MethodOverloadOptionalParameter_Constraints(string shorter, string longer, bool defaultReachable)
    {
        var code = ConstraintCode(shorter, longer, false).Replace("{ } // Reported", defaultReachable ? "{ } // Noncompliant FP" : "{ } // Noncompliant");
        builder.AddSnippet(code).WithOptions(LanguageOptions.CSharpLatest).Verify();
    }

    [TestMethod]
    [DataRow(LanguageVersion.CSharp8, true)]
    [DataRow(LanguageVersion.CSharp11, true)]
    [DataRow(LanguageVersion.CSharp12, false)]
    public void MethodOverloadOptionalParameter_InTakesRef_CompilerAgrees(LanguageVersion version, bool defaultReachable)
    {
        var code = """
            public class Overloads
            {
                public void InTakesRef(in int x) { }
                public void InTakesRef(ref int x, int y = 0) { }
                public void Call() { var v = 0; InTakesRef(ref v); }
            }
            """;
        var snippet = new SnippetCompiler(code, true, AnalyzerLanguage.CSharp, parseOptions: new CSharpParseOptions(version));
        var call = snippet.Tree.GetRoot(TestContext.CancellationToken).DescendantNodes().OfType<InvocationExpressionSyntax>().Single();
        (snippet.Model.GetSymbolInfo(call, TestContext.CancellationToken).Symbol is IMethodSymbol { Parameters.Length: 2 }).Should().Be(defaultReachable);
    }

    // Validates the DefaultReachable column against the compiler: compiles calls with representative argument types and checks which overload they bind to.
    [TestMethod]
    [DynamicData(nameof(ConstraintRows))]
    public void MethodOverloadOptionalParameter_Constraints_CompilerAgrees(string shorter, string longer, bool defaultReachable)
    {
        var snippet = new SnippetCompiler(ConstraintCode(shorter, longer, true), true, AnalyzerLanguage.CSharp);
        var boundToLonger = snippet.Tree.GetRoot(TestContext.CancellationToken).DescendantNodes().OfType<InvocationExpressionSyntax>()
            .Count(x => snippet.Model.GetSymbolInfo(x, TestContext.CancellationToken).Symbol is IMethodSymbol { Parameters.Length: 2 });
        (boundToLonger > 0).Should().Be(defaultReachable, "the default value is used by a call without the optional argument");
    }

    private static string ConstraintCode(string shorter, string longer, bool withCalls)
    {
        string[] argumentTypes = ["object", "string", "Plain", "NoCtor", "Exception", "ArgumentException", "IComparable", "CmpClass", "int", "DayOfWeek", "MStruct", "UStruct", "CmpStruct", "int?", "Action", "Enum", "Delegate", "ValueType"];
        var calls = withCalls ? string.Join(" ", argumentTypes.Select((x, i) => $"M(({x})default!);")) : string.Empty;
        return $$"""
            using System;
            public class Plain { }
            public class NoCtor { public NoCtor(int i) { } }
            public class CmpClass : IComparable { public int CompareTo(object o) => 0; }
            public struct MStruct { public string S; }
            public struct UStruct { public int I; }
            public struct CmpStruct : IComparable { public int CompareTo(object o) => 0; }
            public class Overloads
            {
                public void M<T>(T x){{Where(shorter)}} { }
                public void M<T>(T x, int y = 0){{Where(longer)}} { } // Reported
                public void Calls() { {{calls}} }
            }
            """;

        static string Where(string constraints) =>
            constraints.Length == 0 ? string.Empty : $" where T : {constraints}";
    }
}
