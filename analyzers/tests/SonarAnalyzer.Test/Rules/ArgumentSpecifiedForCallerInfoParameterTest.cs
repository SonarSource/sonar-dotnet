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

using SonarAnalyzer.CSharp.Rules;

namespace SonarAnalyzer.Test.Rules;

[TestClass]
public class ArgumentSpecifiedForCallerInfoParameterTest
{
    private readonly VerifierBuilder builder = new VerifierBuilder<ArgumentSpecifiedForCallerInfoParameter>();

    [TestMethod]
    public void ArgumentSpecifiedForCallerInfoParameter() =>
        builder.AddPaths("ArgumentSpecifiedForCallerInfoParameter.cs").Verify();

    [TestMethod]
    public void ArgumentSpecifiedForCallerInfoParameter_CS_Latest() =>
        builder.AddPaths("ArgumentSpecifiedForCallerInfoParameter.Latest.cs")
            .WithOptions(LanguageOptions.CSharpLatest)
            .Verify();

    [TestMethod]
    public void ArgumentSpecifiedForCallerInfoParameter_CodeFix() =>
        builder.WithCodeFix<ArgumentSpecifiedForCallerInfoParameterCodeFix>()
            .AddPaths("ArgumentSpecifiedForCallerInfoParameter.ToFix.cs")
            .WithCodeFixedPaths("ArgumentSpecifiedForCallerInfoParameter.Fixed.cs")
            .VerifyCodeFix();
}
