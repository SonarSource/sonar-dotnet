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

namespace SonarAnalyzer.CSharp.Core.Test.Syntax.Extensions;

[TestClass]
public class VariableDesignationSyntaxWrapperTest
{
    public TestContext TestContext { get; set; }

    [TestMethod]
    [DataRow("var (a, b) = (1, 2);", "a,b")]
    [DataRow("var (a, _) = (1, 2);", "a")]
    [DataRow("var (a, (b, c), d) = (1, (2, 3), 4);", "a,b,c,d")]
    [DataRow("_ = (1, 2) is var (a, b);", "a,b")]
    [DataRow("_ = (1, 2) switch { var (a, b) => true };", "a,b")]
    public void VariableDesignationSyntaxWrapper_DifferentDesignations(string designation, string expectedVariables)
    {
        var tree = CSharpSyntaxTree.ParseText(WrapInMethod(designation), cancellationToken: TestContext.CancellationToken);
        var variableDesignation = (VariableDesignationSyntaxWrapper)tree.GetRoot(TestContext.CancellationToken).DescendantNodesAndSelf().First(VariableDesignationSyntaxWrapper.IsInstance);
        var allVariables = variableDesignation.AllVariables;
        var allVariablesAsString = string.Join(",", allVariables.Select(x => x.WrappedInstance.ToString()));
        allVariablesAsString.Should().Be(expectedVariables);
    }

    private static string WrapInMethod(string code) =>
        $$"""
        public class C
        {
            public void M()
            {
                {{code}}
            }
        }
        """;
}
