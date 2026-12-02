using System.Runtime.CompilerServices;

class ArgumentSpecifiedForCallerInfoParameter
{
    void Callers(string message,
        [CallerMemberName] string memberName = "",
        [CallerFilePath] string filePath = "",
        [CallerLineNumber] int lineNumber = 0) { }

    void Apply()
    {
        Callers("my message", filePath: "aaaa"); // Noncompliant
        Callers("my message", lineNumber: 42); // Noncompliant
    }
}
