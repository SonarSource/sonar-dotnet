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

using FluentAssertions.Extensions;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using SonarAnalyzer.CSharp.Rules;
using static Microsoft.CodeAnalysis.CSharp.SyntaxFactory;

namespace SonarAnalyzer.Test.Rules;

[TestClass]
public partial class UnusedPrivateMemberTest
{
    private readonly VerifierBuilder builder = new VerifierBuilder<UnusedPrivateMember>();

    public TestContext TestContext { get; set; }

    [TestMethod]
    public void UnusedPrivateMember_DebuggerDisplay_Attribute() =>
        builder.AddSnippet("""
            // https://github.com/SonarSource/sonar-dotnet/issues/1195
            [System.Diagnostics.DebuggerDisplay("{field1}", Name = "{Property1} {Property3}", Type = "{Method1()}")]
            public class MethodUsages
            {
               private int field1;
               private int field2; // Noncompliant
               private int Property1 { get; set; }
               private int Property2 { get; set; } // Noncompliant
               private int Property3 { get; set; }
               private int Method1() { return 0; }
               private int Method2() { return 0; } // Noncompliant

               public void Method()
               {
                   var x = Property3;
               }
            }
            """).Verify();

    [TestMethod]
    public void UnusedPrivateMember_Members_With_Attributes_Are_Not_Removable() =>
        builder.AddSnippet("""
            using System;
            public class FieldUsages
            {
                [Obsolete]
                private int field1;

                [Obsolete]
                private int Property1 { get; set; }

                [Obsolete]
                private int Method1() { return 0; }

                [Obsolete]
                private class Class1 { }
            }
            """).VerifyNoIssues();

    [TestMethod]
    public void UnusedPrivateMember_Assembly_Level_Attributes() =>
        builder.AddSnippet("""
            [assembly: System.Reflection.AssemblyCompany(Foo.Constants.AppCompany)]
            public static class Foo
            {
                internal static class Constants // Compliant, detect usages from assembly level attributes.
                {
                    public const string AppCompany = "foo";
                }
            }
            """).VerifyNoIssues();

    [TestMethod]
    public void UnusedPrivateMemberWithPartialClasses() =>
        builder.AddPaths("UnusedPrivateMember.part1.cs", "UnusedPrivateMember.part2.cs").Verify();

    [TestMethod]
    public void UnusedPrivateMember_Methods_EventHandler() =>
        // Event handler methods are not reported because in WPF an event handler
        // could be added through XAML and no warning will be generated if the
        // method is removed, which could lead to serious problems that are hard
        // to diagnose.
        builder.AddSnippet("""
            using System;
            public class NewClass
            {
               private void Handler(object sender, EventArgs e) { } // Compliant
            }
            public partial class PartialClass
            {
               private void Handler(object sender, EventArgs e) { } // intentional False Negative
            }
            """).VerifyNoIssues();

    [TestMethod]
    public void UnusedPrivateMember_Unity3D_Ignored() =>
        builder.AddSnippet("""
            // https://github.com/SonarSource/sonar-dotnet/issues/159
            public class UnityMessages1 : UnityEngine.MonoBehaviour
            {
                private void SomeMethod(bool hasFocus) { } // Compliant
            }

            public class UnityMessages2 : UnityEngine.ScriptableObject
            {
                private void SomeMethod(bool hasFocus) { } // Compliant
            }

            public class UnityMessages3 : UnityEditor.AssetPostprocessor
            {
                private void SomeMethod(bool hasFocus) { } // Compliant
            }

            public class UnityMessages4 : UnityEditor.AssetModificationProcessor
            {
                private void SomeMethod(bool hasFocus) { } // Compliant
            }

            // Unity3D does not seem to be available as a nuget package and we cannot use the original classes
            namespace UnityEngine
            {
                public class MonoBehaviour { }
                public class ScriptableObject { }
            }
            namespace UnityEditor
            {
                public class AssetPostprocessor { }
                public class AssetModificationProcessor { }
            }
            """).VerifyNoIssues();

    [TestMethod]
    public void EntityFrameworkMigration_Ignored() =>
        builder.AddSnippet("""
            namespace EntityFrameworkMigrations
            {
                using Microsoft.EntityFrameworkCore.Migrations;

                public class SkipMigration : Migration
                {
                    private void SomeMethod(bool condition) { } // Compliant

                    protected override void Up(MigrationBuilder migrationBuilder) { }
                }
            }
            """)
            .AddReferences(EntityFrameworkCoreReferences("7.0.14"))
            .VerifyNoIssues();

    [TestMethod]
    [DataRow(ProjectType.Product)]
    [DataRow(ProjectType.Test)]
    public void UnusedPrivateMember(ProjectType projectType) =>
        builder.AddPaths("UnusedPrivateMember.cs").AddReferences(TestCompiler.ProjectTypeReference(projectType)).Verify();

    [TestMethod]
    public void UnusedPrivateMember_CS_Latest()
    {
        var latestBuilder = builder.AddPaths("UnusedPrivateMember.Latest.cs", "UnusedPrivateMember.Latest.Partial.cs")
            .WithOptions(LanguageOptions.CSharpLatest)
            .AddReferences(MetadataReferenceFacade.NetStandard21)
            .AddReferences(MetadataReferenceFacade.MicrosoftExtensionsDependencyInjectionAbstractions);
#if NET
        // The typeof-based and single-type-argument DI registration overloads make the compiler bind against
        // factory overloads whose signature references IServiceProvider, which lives in System.ComponentModel.
        latestBuilder = latestBuilder.AddReferences([CoreMetadataReference.SystemComponentModel]);
#endif
        latestBuilder.Verify();
    }

    [TestMethod]
    public void UnusedPrivateMember_TopLevelStatements() =>
        builder.AddPaths("UnusedPrivateMember.TopLevelStatements.cs").WithTopLevelStatements().Verify();

#if NET

    [TestMethod]
    public void UnusedPrivateMemeber_EntityFramework_DontRaiseOnUnusedEntityPropertiesPrivateSetters() =>
        builder.AddSnippet("""
            // Repro https://github.com/SonarSource/sonar-dotnet/issues/9416
            using Microsoft.EntityFrameworkCore;

            internal class MyContext : DbContext
            {
                public DbSet<Blog> Blogs { get; set; }
            }

            public class Blog
            {
                public Blog(int id, string name)
                {
                    Name = name;
                }

                public int Id { get; private set; }         // Noncompliant FP
                public string Name { get; private set; }
            }
            """)
            .AddReferences(NuGetMetadataReference.MicrosoftEntityFrameworkCore("8.0.6"))
            .Verify();
#endif

    [TestMethod]
    public void UnusedPrivateMember_CodeFix() =>
        builder.AddPaths("UnusedPrivateMember.cs")
            .WithCodeFix<UnusedPrivateMemberCodeFix>()
            .WithCodeFixedPaths("UnusedPrivateMember.Fixed.cs", "UnusedPrivateMember.Fixed.Batch.cs")
            .VerifyCodeFix();

    [TestMethod]
    public void UnusedPrivateMember_UsedInGeneratedFile() =>
        builder.AddPaths("UnusedPrivateMember.CalledFromGenerated.cs", "UnusedPrivateMember.Generated.cs").VerifyNoIssues();

    [TestMethod]
    public void UnusedPrivateMember_Performance() =>
        // Once the NuGet packages are downloaded, the time to execute the analyzer on the given file is
        // about ~1 sec. It was reduced from ~11 min by skipping Guids when processing ObjectCreationExpression.
        // The threshold is set here to 30 seconds to avoid flaky builds due to slow build agents or network connections.
        builder.AddPaths("UnusedPrivateMember.Performance.cs")
            .AddReferences(EntityFrameworkCoreReferences("5.0.12"))   // The latest before 6.0.0 for .NET 6 that has Linq versioning collision issue
            .Invoking(x => x.VerifyNoIssues())
            .ExecutionTime()
            .Should().BeLessOrEqualTo(30.Seconds());

    // NET-4632: exercise the helper directly because the normal verifier fails on the required nesting depth.
    [TestMethod]
    [DataRow(1, true)]
    [DataRow(5000, false)]
    public void UnusedPrivateMember_InternalTypeUsages_TraversalCompleteness(int nestingDepth, bool expectedFullyVisited)
    {
        var declaringTree = CSharpSyntaxTree.ParseText(
            "public class DeclaringType { internal class InternalType { } }",
            path: "Declaring.cs",
            cancellationToken: TestContext.CancellationToken);
        var usageTree = CSharpSyntaxTree.Create(UsageCompilationUnit(nestingDepth), path: "Usage.cs");
        var compilation = SolutionBuilder.Create().AddProject(AnalyzerLanguage.CSharp).GetCompilation().AddSyntaxTrees(declaringTree, usageTree);
        var symbol = compilation.GetTypeByMetadataName("DeclaringType+InternalType");
        symbol.Should().NotBeNull();
        var removableInternalTypes = new HashSet<ISymbol>(SymbolEqualityComparer.Default) { symbol };

        // The test thread's stack size depends on the environment, so walk on a thread with a small fixed stack to exhaust it on every OS.
        var (fullyVisited, usageCollector) = FixedStackThread.Run(() =>
            {
                var visited = SonarAnalyzer.CSharp.Rules.UnusedPrivateMember.VisitInternalTypeUsages(compilation, removableInternalTypes, isRazorAnalysisEnabled: false, out var collector);
                return (visited, collector);
            });

        fullyVisited.Should().Be(expectedFullyVisited);
        if (expectedFullyVisited)
        {
            usageCollector.UsedSymbols.Should().Contain(symbol);
        }
        else
        {
            usageCollector.UsedSymbols.Should().NotContain(symbol);
        }
    }

    private static ImmutableArray<MetadataReference> EntityFrameworkCoreReferences(string entityFrameworkVersion) =>
        MetadataReferenceFacade.NetStandard
            .Concat(NuGetMetadataReference.MicrosoftEntityFrameworkCoreSqlServer(entityFrameworkVersion))
            .Concat(NuGetMetadataReference.MicrosoftEntityFrameworkCoreRelational(entityFrameworkVersion))
            .ToImmutableArray();

    private static CompilationUnitSyntax UsageCompilationUnit(int nestingDepth)
    {
        var statement = ParseStatement("new DeclaringType.InternalType();");
        for (var i = 0; i < nestingDepth; i++)
        {
            statement = IfStatement(LiteralExpression(SyntaxKind.TrueLiteralExpression), Block(statement));
        }

        return CompilationUnit().AddMembers(
            ClassDeclaration("UsageType").AddMembers(
                MethodDeclaration(PredefinedType(Token(SyntaxKind.VoidKeyword)), "Method")
                    .AddBodyStatements(statement)));
    }
}
