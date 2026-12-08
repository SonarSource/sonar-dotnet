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

using System.Runtime.CompilerServices;

namespace SonarAnalyzer.Test.TestFramework.Tests.Common;

[TestClass]
public class FixedStackThreadTest
{
    [TestMethod]
    public void Run_ReturnsResult() =>
        FixedStackThread.Run(() => 42).Should().Be(42);

    [TestMethod]
    public void Run_UsesDedicatedThread() =>
        FixedStackThread.Run(() => Environment.CurrentManagedThreadId).Should().NotBe(Environment.CurrentManagedThreadId);

    [TestMethod]
    public void Run_PropagatesException() =>
        FluentActions.Invoking(() => FixedStackThread.Run<int>(() => throw new InvalidOperationException("Lorem ipsum"))).Should().Throw<InvalidOperationException>()
            .WithMessage("Lorem ipsum");

    [TestMethod]
    public void Run_SmallStack_ExhaustsAtBoundedDepth()
    {
        // 100 000 frames would not fit into the small stack on any platform, so the guard must fire before that.
        var depth = FixedStackThread.Run(RecurseUntilInsufficientStack);
        depth.Should().BeInRange(1, 100_000);
    }

    [TestMethod]
    public void Run_LargerStack_AllowsDeeperRecursion() =>
        FixedStackThread.Run(RecurseUntilInsufficientStack, 4 * FixedStackThread.SmallStackSize)
            .Should().BeGreaterThan(FixedStackThread.Run(RecurseUntilInsufficientStack));

    [MethodImpl(MethodImplOptions.NoInlining)]
    private static int RecurseUntilInsufficientStack() =>
        RuntimeHelpers.TryEnsureSufficientExecutionStack()
            ? 1 + RecurseUntilInsufficientStack()
            : 0;
}
