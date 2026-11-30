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

namespace SonarAnalyzer.Test.LiveVariableAnalysis;

public partial class RoslynLiveVariableAnalysisTest
{
    [TestMethod]
    public void StaticLocalFunction_Expression_LiveIn()
    {
        var code = """
            outParameter = LocalFunction(intParameter);
            static int LocalFunction(int a) => a + 1;
            """;
        var context = CreateContextCS(code, "LocalFunction", "out int outParameter");
        context.ValidateEntry(LiveIn("a"), LiveOut("a"));
        context.Validate("a + 1", LiveIn("a"));
        context.ValidateExit();
    }

    [TestMethod]
    public void StaticLocalFunction_Expression_NotLiveIn_NotLiveOut()
    {
        var code = """
            outParameter = LocalFunction(0);
            static int LocalFunction(int a) => 42;
            """;
        var context = CreateContextCS(code, "LocalFunction", "out int outParameter");
        context.ValidateEntry();
        context.Validate("42");
        context.ValidateExit();
    }

    [TestMethod]
    public void StaticLocalFunction_LiveIn()
    {
        var code = """
            outParameter = LocalFunction(intParameter);
            static int LocalFunction(int a)
            {
                return a + 1;
            }
            """;
        var context = CreateContextCS(code, "LocalFunction", "out int outParameter");
        context.ValidateEntry(LiveIn("a"), LiveOut("a"));
        context.Validate("a + 1", LiveIn("a"));
        context.ValidateExit();
    }

    [TestMethod]
    public void StaticLocalFunction_NotLiveIn_NotLivOut()
    {
        var code = """
            outParameter = LocalFunction(0);
            static int LocalFunction(int a)
            {
                return 42;
            }
            """;
        var context = CreateContextCS(code, "LocalFunction", "out int outParameter");
        context.ValidateEntry();
        context.Validate("42");
        context.ValidateExit();
    }

    [TestMethod]
    public void StaticLocalFunction_Recursive()
    {
        var code = """
            outParameter = LocalFunction(intParameter);
            static int LocalFunction(int a)
            {
                if(a <= 0)
                    return 0;
                else
                    return LocalFunction(a - 1);
            };
            """;
        var context = CreateContextCS(code, "LocalFunction", "out int outParameter");
        context.ValidateEntry(LiveIn("a"), LiveOut("a"));
        context.Validate("0");
        context.Validate("LocalFunction(a - 1)", LiveIn("a"));
        context.ValidateExit();
    }

    [TestMethod]
    public void LocalFunctionInvocation_LiveIn()
    {
        var code = """
            var variable = 42;
            if (boolParameter)
                return;
            LocalFunction();

            int LocalFunction() => variable;
            """;
        var context = CreateContextCS(code);
        context.ValidateEntry(LiveIn("boolParameter"), LiveOut("boolParameter"));
        context.Validate("boolParameter", LiveIn("boolParameter"), LiveOut("variable"));
        context.Validate("LocalFunction();", LiveIn("variable"));
    }

    [TestMethod]
    public void LocalFunctionInvocation_FunctionDeclaredBeforeCode_LiveIn()
    {
        var code = """
            var variable = 42;
            int LocalFunction() => variable;

            if (boolParameter)
                return;
            LocalFunction();
            """;
        var context = CreateContextCS(code);
        context.ValidateEntry(LiveIn("boolParameter"), LiveOut("boolParameter"));
        context.Validate("boolParameter", LiveIn("boolParameter"), LiveOut("variable"));
        context.Validate("LocalFunction();", LiveIn("variable"));
    }

    [TestMethod]
    public void LocalFunctionInvocation_Generic_LiveIn()
    {
        var code = """
            var variable = 42;
            if (boolParameter)
                return;
            LocalFunction<int>();

            int LocalFunction<T>() => variable;
            """;
        var context = CreateContextCS(code);
        context.ValidateEntry(LiveIn("boolParameter"), LiveOut("boolParameter"));
        context.Validate("boolParameter", LiveIn("boolParameter"), LiveOut("variable"));
        context.Validate("LocalFunction<int>();", LiveIn("variable"));
    }

    [TestMethod]
    public void LocalFunctionInvocation_NestedGeneric_LiveIn()
    {
        var code = """
            var variable = 42;
            if (boolParameter)
                return;
            LocalFunction<int>();

            int LocalFunction<T>()
            {
                return Nested<string>();

                int Nested<TT>() => variable;
            }
            """;
        var context = CreateContextCS(code);
        context.ValidateEntry(LiveIn("boolParameter"), LiveOut("boolParameter"));
        context.Validate("boolParameter", LiveIn("boolParameter"), LiveOut("variable"));
        context.Validate("LocalFunction<int>();", LiveIn("variable"));
    }

    [TestMethod]
    public void LocalFunctionInvocation_NotLiveIn()
    {
        var code = """
            var variable = 42;
            if (boolParameter)
                return;
            LocalFunction();
            Method(variable);

            void LocalFunction()
            {
                variable = 0;
            }
            """;
        var context = CreateContextCS(code);
        context.ValidateEntry(LiveIn("boolParameter"), LiveOut("boolParameter"));
        context.Validate("boolParameter", LiveIn("boolParameter"));
        context.Validate("LocalFunction();");
    }

    [TestMethod]
    public void LocalFunctionInvocation_NestedArgument_NotLiveIn()
    {
        var code = """
            LocalFunction(40);

            int LocalFunction(int cnt) => cnt + 2;
            """;
        var context = CreateContextCS(code);
        context.ValidateEntry();
        context.Validate("LocalFunction(40);");
    }

    [TestMethod]
    public void LocalFunctionInvocation_NestedVariable_NotLiveIn_NotCaptured()
    {
        var code = """
            LocalFunction();

            void LocalFunction()
            {
                var nested = 42;
                Func<int> f = () => nested;
            }
            """;
        var context = CreateContextCS(code);
        context.ValidateEntry();
        context.Validate("LocalFunction();");
    }

    [TestMethod]
    public void LocalFunctionInvocation_Recursive_LiveIn_WithoutFlowCapture()
    {
        var code = """
            var variable = 42;
            if (boolParameter)
                return;
            LocalFunction(10);

            int LocalFunction(int cnt)
            {
                if (cnt == 0)
                    return 0;
                return variable + LocalFunction(cnt - 1);
            }
            """;
        var context = CreateContextCS(code);
        context.ValidateEntry(LiveIn("boolParameter"), LiveOut("boolParameter"));
        context.Validate("boolParameter", LiveIn("boolParameter"), LiveOut("variable"));
        context.Validate("LocalFunction(10);", LiveIn("variable"));
    }

    [TestMethod]
    public void LocalFunctionInvocation_Recursive_LiveIn_FlowCapture()
    {
        var code = """
            var variable = 42;
            if (boolParameter)
                return;
            LocalFunction(10);

            int LocalFunction(int cnt) => variable + (cnt == 0 ? 0 : LocalFunction(cnt - 1));
            """;
        var context = CreateContextCS(code);
        context.ValidateEntry(LiveIn("boolParameter"), LiveOut("boolParameter"));
        context.Validate("boolParameter", LiveIn("boolParameter"), LiveOut("variable"));
        context.Validate("LocalFunction(10);", LiveIn("variable"));
    }

    [TestMethod]
    public void LocalFunctionInvocation_Recursive_WhenAnalyzingLocalFunctionItself_LiveIn()
    {
        var code = """
            var variable = 42;

            int LocalFunction(int arg)
            {
                return variable + (arg == 0 ? 0 : LocalFunction(arg - 1));
            }
            """;
        // variable is not local, it's defined above the LocalFunction scope
        var context = CreateContextCS(code, "LocalFunction");
        context.ValidateEntry(LiveIn("arg"), LiveOut("arg"));
        context.Validate("variable", LiveIn("arg"), LiveOut("arg"));
        context.Validate("LocalFunction(arg - 1)", LiveIn("arg"));
        context.Validate("0");
    }

    [TestMethod]
    public void LocalFunctionInvocation_CrossReference_LiveIn()
    {
        var code = """
            var variable = 42;
            if (boolParameter)
                return;
            LocalFunction();

            int LocalFunction()
            {
                int First() => Second();
                int Second() => variable;
                return First();
            }
            """;
        var context = CreateContextCS(code);
        context.ValidateEntry(LiveIn("boolParameter"), LiveOut("boolParameter"));
        context.Validate("LocalFunction();", LiveIn("variable"));
    }

    [TestMethod]
    public void LocalFunctionInvocation_CrossReference_WhenAnalyzingLocalFunctionItself_LiveIn()
    {
        var code = """
            int LocalFunction()
            {
                var variable = 42;
                if (boolParameter)
                    return 0;
                int First() => Second();
                int Second() => variable;
                return First();
            }
            """;
        var context = CreateContextCS(code, "LocalFunction");
        context.ValidateEntry();
        context.Validate("boolParameter", LiveOut("variable"));
        context.Validate("First()", LiveIn("variable"));
    }

    [TestMethod]
    public void LocalFunctionInvocation_Nested_LiveIn()
    {
        var code = """
            var variable = 42;
            if (boolParameter)
                return;
            LocalFunction();

            int LocalFunction()
            {
                return Nested();

                int Nested() => variable;
            }
            """;
        var context = CreateContextCS(code);
        context.ValidateEntry(LiveIn("boolParameter"), LiveOut("boolParameter"));
        context.Validate("boolParameter", LiveIn("boolParameter"), LiveOut("variable"));
        context.Validate("LocalFunction();", LiveIn("variable"));
    }

    [TestMethod]
    public void LocalFunctionInvocation_TryCatchFinally_LiveIn()
    {
        var code = """
            var usedInTry = 42;
            var usedInCatch = 42;
            var usedInFinally = 42;
            var usedInUnreachable = 42;
            if (boolParameter)
                return;
            LocalFunction();

            int LocalFunction()
            {
                try
                {
                    Method(usedInTry);
                }
                catch
                {
                    Method(usedInCatch);
                }
                finally
                {
                    Method(usedInFinally);
                }
                return 42;
                Method(usedInUnreachable);
            }
            """;

        var context = CreateContextCS(code);
        context.ValidateEntry(LiveIn("boolParameter"), LiveOut("boolParameter"));
        // usedInUnreachable is here only because of simplified processing inside local functions
        context.Validate("boolParameter", LiveIn("boolParameter"), LiveOut("usedInTry", "usedInCatch", "usedInFinally", "usedInUnreachable"));
        context.Validate("LocalFunction();", LiveIn("usedInTry", "usedInCatch", "usedInFinally", "usedInUnreachable"));
    }

    [TestMethod]
    public void LocalFunctionReference_LiveIn()
    {
        var code = """
            var variable = 42;
            if (boolParameter)
                return;
            Capturing(LocalFunction);

            int LocalFunction(int arg) => arg + variable;
            """;

        var context = CreateContextCS(code);
        context.ValidateEntry(LiveIn("boolParameter"), LiveOut("boolParameter"));
        context.Validate("boolParameter", LiveIn("boolParameter"), LiveOut("variable"));
        context.Validate("Capturing(LocalFunction);", LiveIn("variable"));
    }

    [TestMethod]
    public void LocalFunctionReference_Recursive_LiveIn()
    {
        var code = """
            var variable = 42;
            if (boolParameter)
                return;
            LocalFunction(42);

            void LocalFunction(int arg)
            {
                Enumerable.Empty<object>().Where(IsTrue);

                bool IsTrue(object x)
                {
                    arg--;
                    return arg <= variable || new[] { x }.Any(IsTrue);
                }
            }
            """;
        var context = CreateContextCS(code);
        context.ValidateEntry(LiveIn("boolParameter"), LiveOut("boolParameter"));
        context.Validate("boolParameter", LiveIn("boolParameter"), LiveOut("variable"));
        context.Validate("LocalFunction(42);", LiveIn("variable"));
    }

    [TestMethod]
    public void LocalFunctionReference_Recursive_WhenAnalyzingLocalFunctionItself_LiveIn()
    {
        var code = """
            var variable = 42;

            int LocalFunction(int arg)
            {
                Capturing(LocalFunction);
                return variable + arg;
            }
            """;
        // variable is not local, it's defined above the LocalFunction scope
        var context = CreateContextCS(code, "LocalFunction");
        context.ValidateEntry(LiveIn("arg"), LiveOut("arg"));
        context.Validate("Capturing(LocalFunction);", LiveIn("arg"));
    }

    [TestMethod]
    public void LocalFunctionCapture_CapturedLocalFunction_Captured()
    {
        // Local function using ?? (FlowCapture in CFG) is called from inside a lambda.
        // ResolveCaptures must be called for the local function CFG so that FlowCaptureReference resolves to "variable".
        var code = """
            var variable = "value";
            if (boolParameter)
                return;
            Capturing(() => LocalFunction());

            string LocalFunction() => variable ?? "default";
            """;
        var context = CreateContextCS(code);
        context.ValidateEntry(Captured("variable"), LiveIn("boolParameter"), LiveOut("boolParameter"));
        context.Validate("boolParameter", Captured("variable"), LiveIn("boolParameter"));
        context.Validate("Capturing(() => LocalFunction());", Captured("variable"));
    }

    [TestMethod]
    public void LocalFunctionCapture_AnonymousFunction_FlowCapture_Captured()
    {
        // Lambda using ?? (FlowCapture in CFG) directly captures a variable.
        // ResolveCaptures must be called for the anonymous function CFG so that FlowCaptureReference resolves to "variable".
        var code = """
            var variable = "value";
            if (boolParameter)
                return;
            Capturing(() => variable ?? "default");
            """;
        var context = CreateContextCS(code);
        context.ValidateEntry(Captured("variable"), LiveIn("boolParameter"), LiveOut("boolParameter"));
        context.Validate("boolParameter", Captured("variable"), LiveIn("boolParameter"));
        context.Validate("Capturing(() => variable ?? \"default\");", Captured("variable"));
    }

    [TestMethod]
    public void LocalFunctionCapture_LambdaInsideLocalFunctionCallsThatLocalFunction_DoesNotRecurseInfinitely()
    {
        // Regression test: a lambda inside a local function that calls that local function used to recurse forever in CapturedByLambda.
        var code = """
            LocalFunction();

            int LocalFunction()
            {
                Func<int> f = () => LocalFunction();
                return f();
            }
            """;
        var context = CreateContextCS(code);
        context.ValidateEntry();
    }

    [TestMethod]
    public void LocalFunctionReference_FlowCapture_LiveIn()
    {
        // Local function using ?? (FlowCapture in CFG) is passed as a method reference.
        // ResolveCaptures must be called for the local function CFG so that FlowCaptureReference resolves to "variable".
        var code = """
            var variable = "value";
            if (boolParameter)
                return;
            Capturing(LocalFunction);

            string LocalFunction() => variable ?? "default";
            """;
        var context = CreateContextCS(code);
        context.ValidateEntry(LiveIn("boolParameter"), LiveOut("boolParameter"));
        context.Validate("boolParameter", LiveIn("boolParameter"), LiveOut("variable"));
        context.Validate("Capturing(LocalFunction);", LiveIn("variable"));
    }
}
