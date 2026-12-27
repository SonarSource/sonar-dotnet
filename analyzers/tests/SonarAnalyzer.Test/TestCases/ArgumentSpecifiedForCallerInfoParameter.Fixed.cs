using System.Runtime.CompilerServices;

class ArgumentSpecifiedForCallerInfoParameter
{
    void Callers(string message,
        [CallerMemberName] string memberName = "",
        [CallerFilePath] string filePath = "",
        [CallerLineNumber] int lineNumber = 0) { }

    void Other([CallerFilePath] string filePath = "", int value = 0) { }

    string GetPath() => "path";

    void Apply()
    {
        Callers("my message"); // Fixed
        Callers("my message"); // Fixed
        Callers("my message", "member"); // Fixed
        Other("file", 1); // Fixed
        Other(filePath: "file", 1); // Fixed
        Callers("my message", filePath: GetPath()); // Fixed
        Callers("my message" /* Keep this comment */); // Fixed
        Callers(
            "my message"); // Fixed
        Callers(
            "my message" // Fixed
            );
    }
}
