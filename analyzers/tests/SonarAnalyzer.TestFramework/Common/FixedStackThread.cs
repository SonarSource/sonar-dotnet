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

using System.Runtime.ExceptionServices;

namespace SonarAnalyzer.TestFramework.Common;

/// <summary>
/// Runs code on a dedicated thread with an explicit stack size.
/// The stack size of the test thread depends on the environment (e.g. "ulimit -s" on Linux), so the depth at which
/// <see cref="System.Runtime.CompilerServices.RuntimeHelpers.EnsureSufficientExecutionStack"/> throws <see cref="InsufficientExecutionStackException"/> is not portable.
/// Running on a thread with a small fixed stack makes stack-exhaustion tests behave the same on all operating systems and machines.
/// </summary>
public static class FixedStackThread
{
    public const int SmallStackSize = 256 * 1024;

    public static T Run<T>(Func<T> func, int maxStackSize = SmallStackSize)
    {
        var result = default(T);
        ExceptionDispatchInfo exception = null;
        var thread = new Thread(() =>
            {
                try
                {
                    result = func();
                }
                catch (Exception ex)
                {
                    exception = ExceptionDispatchInfo.Capture(ex);
                }
            },
            maxStackSize);
        thread.Start();
        thread.Join();
        exception?.Throw();
        return result;
    }
}
