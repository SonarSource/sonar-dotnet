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

using Microsoft.CodeAnalysis.Operations;
using SonarAnalyzer.CFG.Operations.Utilities;

namespace SonarAnalyzer.Test.Operations.Utilities;

[TestClass]
public class OperationFinderTest
{
    [TestMethod]
    public void ValidateFinder()
    {
        const string code = """
            public class Sample
            {
                int field;

                public void Method(bool condition)
                {
                    if (condition)
                        field = 42 + 43;
                }
            }
            """;
        var cfg = TestCompiler.CompileCfgCS(code);
        var assign = cfg.Blocks[2];
        var finder = new FirstNumericLiteralFinder();
        finder.TryFind(cfg.EntryBlock, out var result).Should().BeFalse();
        result.Should().Be(default);
        finder.TryFind(assign, out result).Should().BeTrue();
        result.Should().Be(42);
    }

    private class FirstNumericLiteralFinder : OperationFinder<int>
    {
        protected override bool TryFindOperation(IOperation operation, out int result)
        {
            if (operation is ILiteralOperation)
            {
                result = (int)operation.ConstantValue.Value;
                return true;
            }
            result = default;
            return false;
        }
    }
}
