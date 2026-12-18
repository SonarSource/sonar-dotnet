# Building, Testing and Debugging the .NET Analyzer

All C# and VB.NET code analyzers present in SonarQube are being developed here. These analyzers rely on Roslyn 1.3.2 API.

Before following any of the guides below, if you are external contributor you need to delete `analyzers\NuGet.Config`.

## Working with the code

1. Clone [this repository](https://github.com/SonarSource/sonar-dotnet.git)
1. Open `analyzers\SonarAnalyzer.sln`

## Developing with Visual Studio 2022 or Rider

Visual Studio 2022 version 17.6+ is required to build the project (due to source generators) and run the unit tests.

1. [Visual Studio 2022](https://visualstudio.microsoft.com/vs/) or [Rider](https://www.jetbrains.com/rider/download)
1. When using Visual Studio, ensure to install the following Workloads:
    - ASP.NET and web development
    - .NET desktop development
    - Visual Studio extension development
1. Ensure to install *Individual components*:
    - .NET Framework 4.8 SDK
    - .NET Framework 4.8 Targeting pack
    - .NET Framework 4.7.2 Targeting pack
    - .NET SDK
    - .NET Compiler Platform SDK
1. The following environment variables must be set:
    - **JAVA_HOME** (e.g. `C:\Program Files\Java\jdk-11.0.2`)
    - **MSBUILD_PATH** - path to the MSBuild.exe executable (MSBuild 16 e.g. `C:\Program Files\Microsoft Visual Studio\2022\Community\MSBuild\Current\Bin\MSBuild.exe`)
    - **NUGET_PATH** - path to the nuget.exe executable (related to the [plugin integration tests](./contributing-analyzer.md#java-its) 
    - **PATH** - the **PATH** variable must contain (*system* scope):
        - dotnet core installation folder (`C:\Program Files\dotnet\`)
        - MSBuild bin folder (`C:\Program Files\Microsoft Visual Studio\2022\Community\MSBuild\Current\Bin`)
        - visual studo installer folder (for vswhere.exe) (`C:\Program Files (x86)\Microsoft Visual Studio\Installer`)
        - nuget executable folder (`C:\Program Files\nuget`)
        - JDK bin folder (`C:\Program Files\Java\jdk-11.0.2\bin`)
        - %M2_HOME%\bin (`C:\Program Files\JetBrains\IntelliJ IDEA\plugins\maven\lib\maven3\bin` [Maven cli](https://maven.apache.org/install.html). Here installed via IntelliJ IDEA.)
        - SonarScanner for .NET folder and to the Scanner CLI ([SonarScanner download](https://github.com/SonarSource/sonar-scanner-msbuild/releases))
    -  **Sonar internal only** These two steps require access to SonarSource internal resources and are not possible for external contributors
        - **ORCHESTRATOR_CONFIG_URL** - url to `orchestrator.properties` file (for integration tests) in uri form (i.e. `file:///c:/something/orchestrator.properties`). See also: [Documentation in the orchestrator repository](https://github.com/sonarsource/orchestrator#configuration)
        - **ARTIFACTORY_USER** your repox.jfrog username (see e.g. `orchestrator.properties`)
        - **ARTIFACTORY_PASSWORD** the identity token for repox.jfrog.
1. Open `analyzers/SonarAnalyzer.sln`

## Tests

### Running Unit Tests

You can run the Unit Tests via the Test Explorer of Visual Studio or using `dotnet test analyzers\SonarAnalyzer.sln`

### Writing Unit Tests

Rule tests are written in source files and setup like this:

```cs
public class MyAnalyzerTest
{
    private readonly VerifierBuilder verifier = new VerifierBuilder<MyAnalyzer>();

    [TestMethod]
    public void MyAnalyzer_CSharp10()
    {
        verifier
            .AddPaths("MyAnalyzer.CSharp10.cs") // searched in analyzers\tests\SonarAnalyzer.Test\TestCases\
            .AddReferences(MetadataReferenceFacade.SystemData);
            .WithOptions(ParseOptionsHelper.FromCSharp10)
            .Verify();
    }
}
```

In the test files [special annotations](verifier-syntax.md) are used to describe the non-compliant code.

```cs
    private void MyMethod() // Noncompliant {{Remove this unused private method}}
    //           ^^^^^^^^
```

### Debug an analysis started from the command line / Java ITs

If you want to debug the analysis of a project, you can add a [`Debugger.Launch()`](https://docs.microsoft.com/en-us/dotnet/api/system.diagnostics.debugger.launch) breakpoint in the class you want to debug. Rebuild `SonarAnalyzer.sln` and link the analyzer debug binaries to the project you want to debug the analysis for.

- If you are analyzing the project with the Scanner for .NET, after the begin step you can replace the binaries in the local cache (`%TEMP%\.sonarqube\resources\` - the `0` folder for the C# Analyzer, the `1` folder for the VB .NET analyzer), and then run the build.
- If you don't want to use the Scanner for .NET, you can manually reference the binaries in `analyzers/packaging/binaries/` in the {cs,vb}proj file with `<Analyzer Include=... />` items (see [Directory.Build.targets](../analyzers/its/Directory.Build.targets#L55) as an example)

Please note that if the rule is not in SonarWay, you will also need to enable it in a RuleSet file and link it in the {cs,vb}proj file with the `<CodeAnalysisRuleSet>` property (see [example](../analyzers/src/Directory.Build.targets#L8)).

This also works with the Java ITs, as long as the debug assemblies are in the folder which is used by the Java ITs.

When running the build and doing the Roslyn analysis, when hitting the `Debugger.Launch()` line, a UI window will prompt you to choose a debugger, where your IDE should show up - you will be able to open the solution and debug.

After the debug session, remove the `Debugger.Launch()` line.

### Java ITs

**Internal only**

* Use IntelliJ IDEA
  * Follow the [Code Style Configuration for Intellij](https://github.com/SonarSource/sonar-developer-toolset#code-style-configuration-for-intellij) instructions
  * Open the root folder of the repo
  * Make sure the `its`, `sonar-csharp-plugin`, `sonar-dotnet-core`, and `sonar-vbnet-plugin` folders are are imported as Maven modules (indicated by a blue square). Search for `pom.xml` in the folders and make it a maven project if not.
* Create `settings.xml` in the `%USERPROFILE%\.m2` directory. A template can be found in the [Developer box section in the extranet](https://xtranet-sonarsource.atlassian.net/wiki/spaces/DEV/pages/776711/Developer+Box#Maven-Settings). Change the username and password settings with the values from the environment variables above.
* Run `mvn install clean -DskipTests=true` in the respective directories (pom.xml).
* Use the IDE to run unit tests in the projects.

## Claude Code Integration (SQAA and CAG)

The repo ships MCP config enabling SonarQube [Context Augmentation (CAG)](https://www.sonarsource.com/resources/library/sonar-context-augmentation-claude-code/) and [Agentic Analysis (SQAA)](https://www.sonarsource.com/resources/library/set-up-the-sonarqube-plugin-for-claude-code/). One-time setup per developer:

1. Ensure Docker is running when starting a Claude Code session.
2. Set the `SONARQUBE_TOKEN` environment variable to your SonarQube user token.

## Contributing

Please see the [How to contribute](../README.md#how-to-contribute) section for details on
contributing changes back to the code.
