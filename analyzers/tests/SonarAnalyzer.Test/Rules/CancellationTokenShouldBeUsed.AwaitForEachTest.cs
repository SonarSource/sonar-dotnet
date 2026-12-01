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
public class CancellationTokenShouldBeUsedAwaitForEachTest
{
    private readonly VerifierBuilder builder = new VerifierBuilder<CancellationTokenShouldBeUsed>()
        .WithOnlyDiagnostics(CancellationTokenShouldBeUsed.RuleS9426)
        .WithOptions(LanguageOptions.CSharpLatest);

    [TestMethod]
    public void CancellationTokenShouldBeUsed_AwaitForEach_CS() =>
        builder.AddPaths("CancellationTokenShouldBeUsed.AwaitForEach.cs").Verify();

#if NET // IAsyncEnumerable is not available in the net48 references and CSharpLatest is not tested there

    [TestMethod]
    public void CancellationTokenShouldBeUsed_AwaitForEach_MetadataProducer_CS() =>
        builder
            // Models a reference assembly: the producer takes the token, but the [EnumeratorCancellation] attribute is not visible.
            .AddMetadataSnippet("""
                using System.Collections.Generic;
                using System.Threading;

                public static class MetadataProducer
                {
                    public static IAsyncEnumerable<int> GetItemsAsync(CancellationToken token = default) => throw null;
                }
                """)
            .AddSnippet("""
                using System.Threading;
                using System.Threading.Tasks;

                public class MetadataProducerCases
                {
                    public async Task Compliant_MetadataProducer(CancellationToken token)
                    {
                        await foreach (var item in MetadataProducer.GetItemsAsync(token)) // Compliant NET-5074 - the attribute is not visible in metadata, a token passed at the call is honored regardless
                        {
                        }
                    }
                }
                """)
            .VerifyNoIssues();

    // NET-5213 reproducer: both rules fire on the same call, each suggesting a different fix for the same missing token. S8949 should win, S9426 should stay silent.
    [TestMethod]
    public void CancellationTokenShouldBeUsed_BothRules_ReportSameCall() =>
        new VerifierBuilder<CancellationTokenShouldBeUsed>()
            .WithOnlyDiagnostics(CancellationTokenShouldBeUsed.RuleS8949, CancellationTokenShouldBeUsed.RuleS9426)
            .WithOptions(LanguageOptions.CSharpLatest)
            .AddSnippet("""
                using System.Collections.Generic;
                using System.Runtime.CompilerServices;
                using System.Threading;
                using System.Threading.Tasks;

                public class C
                {
                    static async IAsyncEnumerable<int> GetItemsAsync([EnumeratorCancellation] CancellationToken token = default) { yield return 1; await Task.Yield(); }

                    public async Task M(CancellationToken token) // Secondary [flow1, flow2]
                    {
                        await foreach (var item in GetItemsAsync()) // Noncompliant [flow1] {{Pass the 'token' to this method to allow cancellation of the operation, or use 'CancellationToken.None' to opt out explicitly.}}
                                                                    // Noncompliant@-1 [flow2] {{Pass the 'token' to this 'await foreach' via 'WithCancellation' to allow cancellation of the operation.}}
                        {
                        }
                    }
                }
                """)
            .Verify();

#endif
}
