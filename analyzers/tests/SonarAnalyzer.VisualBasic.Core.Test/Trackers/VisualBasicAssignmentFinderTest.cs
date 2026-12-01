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

using SonarAnalyzer.Core.Trackers;

namespace SonarAnalyzer.VisualBasic.Core.Trackers.Test;

[TestClass]
public class VisualBasicAssignmentFinderTest
{
    private static readonly VisualBasicAssignmentFinder Finder = new();

    [TestMethod]
    public void FindLinearPrecedingAssignment_ShadowedBySingleLineLambdaParameter_StopsAtBoundary() =>
        FindResult("""
            items = GetItems()
            Dim act As Action(Of Object) = Sub(items As Object) Use(items)
            """).Should().Be(PrecedingAssignment.None.Instance);

    [TestMethod]
    public void FindLinearPrecedingAssignment_CapturedBySingleLineLambda_ResolvesOuterAssignment() =>
        FindResult("""
            items = GetItems()
            Dim act As Action(Of Object) = Sub(other As Object) Use(items)
            """).Should().BeOfType<PrecedingAssignment.Found>().Which.Assignment.ToString().Should().Be("GetItems()");

    [TestMethod]
    public void FindLinearPrecedingAssignment_ShadowedByMultiLineLambdaParameter_StopsAtBoundary() =>
        FindResult("""
            items = GetItems()
            Dim act As Func(Of Object, Object) = Function(items As Object)
                                                     Return items
                                                 End Function
            """).Should().Be(PrecedingAssignment.None.Instance);

    [TestMethod]
    public void FindLinearPrecedingAssignment_CapturedByMultiLineLambdaWithoutParameters_ResolvesOuterAssignment() =>
        FindResult("""
            items = GetItems()
            Dim act As Func(Of Object) = Function()
                                             Return items
                                         End Function
            """).Should().BeOfType<PrecedingAssignment.Found>().Which.Assignment.ToString().Should().Be("GetItems()");

    [TestMethod]
    public void FindLinearPrecedingAssignment_ShadowedByLambdaParameterDifferentCase_StopsAtBoundary() =>
        FindResult("""
            items = GetItems()
            Dim act As Action(Of Object) = Sub(ITEMS As Object) Use(items)
            """).Should().Be(PrecedingAssignment.None.Instance);

    private static PrecedingAssignment FindResult(string methodBody)
    {
        var code = $"""
            Imports System

            Public Class Sample
                Private items As Object

                Sub M()
                    {methodBody}
                End Sub

                Function GetItems() As Object
                    Return Nothing
                End Function

                Sub Use(x As Object)
                End Sub
            End Class
            """;
        var testCode = new SnippetCompiler(code, false, AnalyzerLanguage.VisualBasic);
        var node = testCode.Nodes<IdentifierNameSyntax>().Last(x => x.ToString() == "items");
        return Finder.FindLinearPrecedingAssignment("items", node);
    }
}
