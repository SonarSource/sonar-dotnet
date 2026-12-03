using System.Runtime.CompilerServices;

class ArgumentSpecifiedForCallerInfoParameter
{
    void Callers(string message,
        [CallerMemberName] string memberName = "",
        [CallerFilePath] string filePath = "",
        [CallerLineNumber] int lineNumber = 0) { }

    void Other([CallerFilePath] string filePath = "", int value = 0) { }

    void Apply()
    {
        Callers("my message", filePath: "aaaa"); // Noncompliant
        Callers("my message", lineNumber: 42); // Noncompliant
        Callers("my message", "member", "file"); // Noncompliant
        Other("file", 1); // Noncompliant, no fix: removing it would shift the next positional argument
    }
}
