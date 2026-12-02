using System.Diagnostics;
using System.Threading.Tasks;

public class Program
{
    private const string fileName = "file";
    private const string extension = "exe";
    private const string compliantField = @$"C:\{fileName}.{extension}";
    private const string noncompliantField = @$"{fileName}.{extension}";

    public void SomeMethod()
    {
        Process.Start(noncompliantField); // Noncompliant
        Process.Start(compliantField);
    }
}

public class Program2
{
    private const string fileName = """file""";
    private const string extension = """exe""";
    private const string compliantField = $"""C:\{fileName}.{extension}""";
    private const string noncompliantField = $"""{fileName}.{extension}""";
    private const string noncompliantNonInterpolatedField = """file.exe""";

    public void SomeMethod()
    {
        Process.Start(noncompliantField); // Noncompliant
        Process.Start(compliantField);
        Process.Start(noncompliantNonInterpolatedField); // Noncompliant
    }
}

// NET-1673
class PrimaryConstructor(string ctorParam = "file.exe")
{
    void Method(string methodParam = "file.exe")
    {
        Process.Start(ctorParam); // Noncompliant
        Process.Start(methodParam); // Noncompliant
        var lambda = (string lambdaParam = "file.exe") => Process.Start(lambdaParam); // Noncompliant
    }
}

class NewEscapeSequence
{
    private const string fileName = ".\efile";

    void EscapeSequence()
    {
        Process.Start(".\efile.fake");   // Noncompliant
        Process.Start("\e/file.exe");    // Noncompliant
        Process.Start($"{fileName}.exe");   // Noncompliant
    }
}

class ProcessRunMethods
{
    async Task Methods(ProcessStartInfo startInfo)
    {
        Process.Run("file.exe");                                                // Noncompliant - NET-4878
        Process.Run(@"C:\file.exe");
        Process.Run("file.exe", ["arg"], silent: true);                         // Noncompliant - NET-4878
        Process.Run(@"C:\file.exe", ["arg"], silent: true);
        await Process.RunAsync("file.exe");                                     // Noncompliant - NET-4878
        await Process.RunAsync(@"C:\file.exe");
        Process.RunAndCaptureText("file.exe");                                  // Noncompliant - NET-4878
        Process.RunAndCaptureText("/usr/bin/file");
        await Process.RunAndCaptureTextAsync("file.exe");                       // Noncompliant - NET-4878
        await Process.RunAndCaptureTextAsync("./file.exe");
        Process.StartAndForget("file.exe");                                     // Noncompliant - NET-4878
        Process.StartAndForget("/usr/bin/file");
        Process.Run(startInfo);
        Process.Run(new ProcessStartInfo("file.exe"));                          // Noncompliant
        Process.StartAndForget(new ProcessStartInfo { FileName = "file.exe" }); // Noncompliant
    }

    async Task NamedArguments(ProcessStartInfo startInfo, string fileName)
    {
        const string relativeFileName = "file.exe";
        Process.Run(startInfo: new ProcessStartInfo("file.exe"));                           // Noncompliant
        Process.Run(startInfo: startInfo);
        await Process.RunAsync(startInfo: new ProcessStartInfo("file.exe"));                // Noncompliant
        await Process.RunAsync(startInfo: startInfo);
        Process.RunAndCaptureText(startInfo: new ProcessStartInfo("file.exe"));             // Noncompliant
        Process.RunAndCaptureText(startInfo: startInfo);
        await Process.RunAndCaptureTextAsync(startInfo: new ProcessStartInfo("file.exe"));  // Noncompliant
        await Process.RunAndCaptureTextAsync(startInfo: startInfo);
        Process.StartAndForget(startInfo: new ProcessStartInfo("file.exe"));                // Noncompliant
        Process.StartAndForget(startInfo: startInfo);
        Process.Run("file.exe", arguments: ["arg"]);                                        // Noncompliant
        Process.Run(@"C:\file.exe", arguments: ["arg"]);
        Process.Run(arguments: ["arg"], fileName: relativeFileName);                        // Noncompliant - NET-5288
        Process.Run(arguments: ["arg"], fileName: fileName);
        Process.Run(arguments: ["arg"], fileName: "file.exe");                              // Noncompliant - NET-5288
        Process.Run(arguments: ["arg"], fileName: @"C:\file.exe");
        await Process.RunAsync(arguments: ["arg"], fileName: "file.exe");                   // Noncompliant - NET-5288
        await Process.RunAsync(arguments: ["arg"], fileName: @"C:\file.exe");
        Process.RunAndCaptureText(arguments: ["arg"], fileName: "file.exe");                // Noncompliant - NET-5288
        Process.RunAndCaptureText(arguments: ["arg"], fileName: "/usr/bin/file");
        await Process.RunAndCaptureTextAsync(arguments: ["arg"], fileName: "file.exe");     // Noncompliant - NET-5288
        await Process.RunAndCaptureTextAsync(arguments: ["arg"], fileName: "./file.exe");
        Process.StartAndForget(arguments: null, fileName: "file.exe");                      // Noncompliant - NET-5288
        Process.StartAndForget(arguments: null, fileName: "/usr/bin/file");
    }
}
