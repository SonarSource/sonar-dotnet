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

using CS = SonarAnalyzer.CSharp.Rules;
using VB = SonarAnalyzer.VisualBasic.Rules;

namespace SonarAnalyzer.Test.Rules;

[TestClass]
public class PropertiesAccessCorrectFieldTest
{
    private readonly VerifierBuilder builderCS = new VerifierBuilder<CS.PropertiesAccessCorrectField>();
    private readonly VerifierBuilder builderVB = new VerifierBuilder<VB.PropertiesAccessCorrectField>();

    private static IEnumerable<MetadataReference> MvvmReferences => NuGetMetadataReference.MvvmLightLibs("5.4.1.1");
    private static IEnumerable<MetadataReference> WpfReferences => MetadataReferenceFacade.PresentationFramework;

    [TestMethod]
    public void PropertiesAccessCorrectField_CS() =>
        builderCS.AddPaths("PropertiesAccessCorrectField.cs").AddReferences(MvvmReferences).Verify();

    [TestMethod]
    public void PropertiesAccessCorrectField_CS_Latest() =>
        builderCS.AddPaths("PropertiesAccessCorrectField.Latest.cs", "PropertiesAccessCorrectField.Latest.Partial.cs").WithOptions(LanguageOptions.CSharpLatest).Verify();

    [TestMethod]
    [OSCondition(OperatingSystems.Windows)]
    public void PropertiesAccessCorrectField_CS_NetFramework() =>
        builderCS.AddPaths("PropertiesAccessCorrectField.NetFramework.cs").AddReferences(WpfReferences).WithNetFrameworkOnly().VerifyNoIssues();

    [TestMethod]
    [OSCondition(OperatingSystems.Windows)]
    public void PropertiesAccessCorrectField_VB_NetFramework() =>
        builderVB.AddPaths("PropertiesAccessCorrectField.NetFramework.vb").AddReferences(WpfReferences).WithNetFrameworkOnly().VerifyNoIssues();

    [TestMethod]
    public void PropertiesAccessCorrectField_VB() =>
        builderVB.AddPaths("PropertiesAccessCorrectField.vb").AddReferences(MvvmReferences).WithOptions(LanguageOptions.FromVisualBasic14).Verify();
}
