Imports System.Diagnostics
Imports System.Threading.Tasks

Public Class ProcessRunMethods

    Public Async Function Methods(StartInfo As ProcessStartInfo) As Task
        Process.Run("file.exe")                                                 ' Noncompliant
        Process.Run("C:\file.exe")
        Process.Run("file.exe", New String() {"arg"}, silent:=True)             ' Noncompliant
        Process.Run("C:\file.exe", New String() {"arg"}, silent:=True)
        Await Process.RunAsync("file.exe")                                      ' Noncompliant
        Await Process.RunAsync("C:\file.exe")
        Await Process.RunAsync("file.exe", New String() {"arg"})                ' Noncompliant
        Await Process.RunAsync("C:\file.exe", New String() {"arg"})
        Process.RunAndCaptureText("file.exe")                                   ' Noncompliant
        Process.RunAndCaptureText("/usr/bin/file")
        Process.RunAndCaptureText("file.exe", New String() {"arg"})             ' Noncompliant
        Process.RunAndCaptureText("/usr/bin/file", New String() {"arg"})
        Await Process.RunAndCaptureTextAsync("file.exe")                        ' Noncompliant
        Await Process.RunAndCaptureTextAsync("./file.exe")
        Await Process.RunAndCaptureTextAsync("file.exe", New String() {"arg"})  ' Noncompliant
        Await Process.RunAndCaptureTextAsync("./file.exe", New String() {"arg"})
        Process.StartAndForget("file.exe")                                      ' Noncompliant
        Process.StartAndForget("C:\file.exe")
        Process.StartAndForget("file.exe", New String() {"arg"})                ' Noncompliant
        Process.StartAndForget("C:\file.exe", New String() {"arg"})

        Process.Run(StartInfo)
        Await Process.RunAsync(StartInfo)
        Process.RunAndCaptureText(StartInfo)
        Await Process.RunAndCaptureTextAsync(StartInfo)
        Process.StartAndForget(StartInfo)
        Process.Run(New ProcessStartInfo("file.exe"))                           ' Noncompliant
        Process.Run(New ProcessStartInfo("C:\file.exe"))
    End Function

    Public Async Function NamedArguments(startInfo As ProcessStartInfo, fileName As String) As Task
        Const relativeFileName As String = "file.exe"
        Process.Run(startInfo:=New ProcessStartInfo("file.exe"))                            ' Noncompliant
        Process.Run(startInfo:=startInfo)
        Await Process.RunAsync(startInfo:=New ProcessStartInfo("file.exe"))                 ' Noncompliant
        Await Process.RunAsync(startInfo:=startInfo)
        Process.RunAndCaptureText(startInfo:=New ProcessStartInfo("file.exe"))              ' Noncompliant
        Process.RunAndCaptureText(startInfo:=startInfo)
        Await Process.RunAndCaptureTextAsync(startInfo:=New ProcessStartInfo("file.exe"))   ' Noncompliant
        Await Process.RunAndCaptureTextAsync(startInfo:=startInfo)
        Process.StartAndForget(startInfo:=New ProcessStartInfo("file.exe"))                 ' Noncompliant
        Process.StartAndForget(startInfo:=startInfo)
        Process.Run("file.exe", arguments:={"arg"})                                         ' Noncompliant
        Process.Run("C:\file.exe", arguments:={"arg"})
        Process.Run(arguments:={"arg"}, fileName:=relativeFileName)                         ' Noncompliant - NET-5288
        Process.Run(arguments:={"arg"}, fileName:=fileName)
        Process.Run(arguments:={"arg"}, fileName:="file.exe")                               ' Noncompliant - NET-5288
        Process.Run(arguments:={"arg"}, fileName:="C:\file.exe")
        Await Process.RunAsync(arguments:={"arg"}, fileName:="file.exe")                    ' Noncompliant - NET-5288
        Await Process.RunAsync(arguments:={"arg"}, fileName:="C:\file.exe")
        Process.RunAndCaptureText(arguments:={"arg"}, fileName:="file.exe")                 ' Noncompliant - NET-5288
        Process.RunAndCaptureText(arguments:={"arg"}, fileName:="/usr/bin/file")
        Await Process.RunAndCaptureTextAsync(arguments:={"arg"}, fileName:="file.exe")      ' Noncompliant - NET-5288
        Await Process.RunAndCaptureTextAsync(arguments:={"arg"}, fileName:="./file.exe")
        Process.StartAndForget(arguments:=Nothing, fileName:="file.exe")                    ' Noncompliant - NET-5288
        Process.StartAndForget(arguments:=Nothing, fileName:="/usr/bin/file")
    End Function

End Class
