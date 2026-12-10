using System;
using System.Collections.Generic;
using System.Runtime.CompilerServices;
using System.Threading;
using System.Threading.Tasks;

public class Producer
{
    public static async IAsyncEnumerable<int> GetItemsAsync() { yield return 1; await Task.Yield(); }
}

// ─── Basic cases: CancellationToken parameter ─────────────────────────────────

public class BasicParameterCases
{
    public async Task Noncompliant(CancellationToken token) // Secondary
    {
        await foreach (var item in Producer.GetItemsAsync()) // Noncompliant {{Pass the 'token' to this 'await foreach' via 'WithCancellation' to allow cancellation of the operation.}}
        {
        }
    }

    public async Task Compliant(CancellationToken token)
    {
        await foreach (var item in Producer.GetItemsAsync().WithCancellation(token)) // Compliant
        {
        }
    }

    public async Task NoTokenInScope()
    {
        await foreach (var item in Producer.GetItemsAsync()) // Compliant — no CancellationToken in scope
        {
        }
    }

    public async Task AlreadyUsingWithCancellation_DifferentToken(CancellationToken token)
    {
        var other = CancellationToken.None;
        await foreach (var item in Producer.GetItemsAsync().WithCancellation(other)) // Compliant — already using WithCancellation, we don't second-guess which token is "more correct"
        {
        }
    }

    public async Task Noncompliant_WithCancellationDefaultLiteral(CancellationToken token) // Secondary
    {
        await foreach (var item in Producer.GetItemsAsync().WithCancellation(default)) // Noncompliant — 'default' is not a deliberate opt-out, unlike 'CancellationToken.None'
        {
        }
    }

    public async Task Compliant_WithCancellationNone(CancellationToken token)
    {
        await foreach (var item in Producer.GetItemsAsync().WithCancellation(CancellationToken.None)) // Compliant — explicit 'CancellationToken.None' is a deliberate opt-out
        {
        }
    }

    public async Task Noncompliant_LocalVariableSource(CancellationToken token) // Secondary
    {
        var producer = Producer.GetItemsAsync();
        await foreach (var item in producer) // Noncompliant — WithCancellation is an extension method, it can still be called on the variable directly
        {
        }
    }

    public async Task Compliant_LocalVariableSourceWithCancellation(CancellationToken token)
    {
        var producer = Producer.GetItemsAsync();
        await foreach (var item in producer.WithCancellation(token)) // Compliant
        {
        }
    }

    public async Task Noncompliant_UnmodifiedParameterSource(IAsyncEnumerable<int> items, CancellationToken token) // Secondary
    {
        await foreach (var item in items) // Noncompliant — 'items' crossed a call boundary, there's no local evidence it's already configured
        {
        }
    }
}

// ─── Parenthesized source expression — must be unwrapped before matching and before the WithCancellation/EnumeratorCancellation exclusions ──

public class ParenthesizedCases
{
    public async Task Noncompliant_ParenthesizedSource(CancellationToken token) // Secondary
    {
        await foreach (var item in (Producer.GetItemsAsync())) // Noncompliant
        {
        }
    }

    public async Task Compliant_ParenthesizedWithCancellation(CancellationToken token)
    {
        await foreach (var item in (Producer.GetItemsAsync().WithCancellation(token))) // Compliant
        {
        }
    }

    public async Task Noncompliant_ParenthesizedWithCancellationDefault(CancellationToken token) // Secondary
    {
        await foreach (var item in (Producer.GetItemsAsync().WithCancellation(default))) // Noncompliant — 'default' is not a deliberate opt-out, same as the unparenthesized case
        {
        }
    }
}

// ─── Member CT sources (field) — proves the shared CT-source-finding logic (common to S8949) is reused ──

public class MemberSourceCases
{
    private CancellationToken _ct; // Secondary

    public async Task Noncompliant()
    {
        await foreach (var item in Producer.GetItemsAsync()) // Noncompliant {{Pass the 'this._ct' to this 'await foreach' via 'WithCancellation' to allow cancellation of the operation.}}
        {
        }
    }
}

// ─── Member/parameter CT sources: a direct CancellationToken should win over a source that merely wraps one ──

public class ShutdownTokenHolder
{
    public CancellationToken Shutdown => default(CancellationToken);
}

public class MemberSourceOrderCases
{
    private readonly ShutdownTokenHolder _holder = new ShutdownTokenHolder();
    private readonly CancellationToken _token; // Secondary

    public async Task Noncompliant()
    {
        await foreach (var item in Producer.GetItemsAsync()) // Noncompliant {{Pass the 'this._token' to this 'await foreach' via 'WithCancellation' to allow cancellation of the operation.}} NET-5339
        {
            _token.ThrowIfCancellationRequested();
        }
    }
}

public class MemberSourceOrderDirectFirstCases
{
    private readonly CancellationToken _token; // Secondary
    private readonly ShutdownTokenHolder _holder = new ShutdownTokenHolder();

    public async Task Noncompliant()
    {
        await foreach (var item in Producer.GetItemsAsync()) // Noncompliant {{Pass the 'this._token' to this 'await foreach' via 'WithCancellation' to allow cancellation of the operation.}}
        {
            _token.ThrowIfCancellationRequested();
        }
    }
}

// ─── Deconstructing 'await foreach' — 'var (a, b)' parses as ForEachVariableStatementSyntax, not ForEachStatementSyntax,
// exercising the SyntaxKindEx.ForEachVariableStatement / CommonForEachStatementSyntaxWrapper path specifically ──────

public class DeconstructingCases
{
    public static async IAsyncEnumerable<(int Key, string Value)> GetPairsAsync() { yield return (1, "a"); await Task.Yield(); }

    public async Task Noncompliant(CancellationToken token) // Secondary
    {
        await foreach (var (key, value) in GetPairsAsync()) // Noncompliant
        {
        }
    }

    public async Task Compliant(CancellationToken token)
    {
        await foreach (var (key, value) in GetPairsAsync().WithCancellation(token)) // Compliant
        {
        }
    }
}

// ─── Not an 'await foreach' — plain synchronous foreach is never flagged ──────

public class SynchronousForEachCases
{
    public void Compliant(CancellationToken token)
    {
        foreach (var item in new[] { 1, 2, 3 }) // Compliant — not an 'await foreach'
        {
        }
    }
}

// ─── Producer already wires the token via [EnumeratorCancellation] — WithCancellation would be redundant ──

public class EnumeratorCancellationCases
{
    public static async IAsyncEnumerable<int> GetItemsAsync([EnumeratorCancellation] CancellationToken token = default) { yield return 1; await Task.Yield(); }
    public static async IAsyncEnumerable<int> GetItemsAsyncUndecorated(CancellationToken token = default) { yield return 1; await Task.Yield(); }

    public async Task Compliant(CancellationToken token)
    {
        await foreach (var item in GetItemsAsync(token)) // Compliant — already wired via [EnumeratorCancellation], WithCancellation would be redundant
        {
        }
    }

    public async Task Compliant_LocalVariableSource(CancellationToken token)
    {
        var items = GetItemsAsync(token); // token flows into the [EnumeratorCancellation] parameter here, not at the foreach
        await foreach (var item in items) // Compliant — already wired, just stored in a variable before the loop
        {
        }
    }

    public async Task Noncompliant_LocalVariableReassigned(CancellationToken token) // Secondary
    {
        var items = GetItemsAsync(token);
        items = GetItemsAsyncUndecorated(); // reassigned to a producer that does NOT wire the token
        await foreach (var item in items) // Noncompliant — the straight-line-preceding assignment is what actually matters, not the first one. Only S9426 is enabled here; with S8949 enabled it reports this producer call instead, see CancellationTokenShouldBeUsed.BothRules.cs
        {
        }
    }

    public async Task Noncompliant_LocalVariableConditionallyReassigned(CancellationToken token, bool flag) // Secondary
    {
        var items = GetItemsAsync(token);
        if (flag)
        {
            items = GetItemsAsyncUndecorated();
        }
        await foreach (var item in items) // Noncompliant — which value 'items' holds here depends on 'flag', so it can't be assumed compliant
        {
        }
    }

    public async Task Compliant_LocalVariableCapturedByLambda(CancellationToken token)
    {
        var items = GetItemsAsync(token);
        Func<Task> consume = async () =>
        {
            await foreach (var item in items) // Compliant - captured, not shadowed: resolves to the outer declaration
            {
            }
        };
        await consume();
    }

    public async Task Noncompliant_ShadowedInLocalFunction(CancellationToken token) // Secondary
    {
        var items = GetItemsAsync(token); // outer 'items' - already configured, must not leak into the local function below

        async Task Local(IAsyncEnumerable<int> items) // inner 'items' parameter shadows the outer local by name only
        {
            await foreach (var item in items) // Noncompliant — the inner 'items' is just a parameter, resolving it to the outer local would be wrong
            {
            }
        }

        await Local(GetItemsAsyncUndecorated());
    }

    public async Task Compliant_UndecoratedParameter(CancellationToken token)
    {
        await foreach (var item in GetItemsAsyncUndecorated(token)) // Compliant NET-5074 — parameter is not decorated with [EnumeratorCancellation], but a token passed at the call is honored by the iterator body
        {
        }
    }

    public async Task Compliant_AnyTokenSuffices(CancellationToken token)
    {
        await foreach (var item in GetItemsAsync(CancellationToken.None)) // Compliant — some CancellationToken was explicitly passed to the [EnumeratorCancellation] parameter, we don't second-guess which one
        {
        }
    }

    // NET-5213: a bare 'default' passes nothing, unlike 'CancellationToken.None' - the same as in S8949.
    public async Task Noncompliant_DefaultLiteralArgument(CancellationToken token) // Secondary
    {
        await foreach (var item in GetItemsAsync(default)) // Noncompliant
        {
        }
    }

    public async Task Noncompliant_NamedDefaultLiteralArgument(CancellationToken token) // Secondary
    {
        await foreach (var item in GetItemsAsync(token: default)) // Noncompliant
        {
        }
    }

    public async Task Noncompliant_DefaultExpressionArgument(CancellationToken token) // Secondary
    {
        await foreach (var item in GetItemsAsync(default(CancellationToken))) // Noncompliant
        {
        }
    }

    public async Task Noncompliant_RelyingOnDefaultValue(CancellationToken token) // Secondary
    {
        await foreach (var item in GetItemsAsync()) // Noncompliant — no argument supplied, the [EnumeratorCancellation] parameter keeps its default value, nothing is actually wired. Only S9426 is enabled here; with S8949 enabled it reports this producer call instead, see CancellationTokenShouldBeUsed.BothRules.cs
        {
        }
    }

    public async Task Compliant_Parenthesized(CancellationToken token)
    {
        await foreach (var item in (GetItemsAsync(token))) // Compliant — parens around the source expression must not defeat the [EnumeratorCancellation] exclusion
        {
        }
    }
}

// ─── The token is passed to the producer, but the call is wrapped — NET-5213, NET-5375 ──

public class WrappedProducerCases
{
    static async IAsyncEnumerable<int> GetItemsAsync([EnumeratorCancellation] CancellationToken token = default) { yield return 1; await Task.Yield(); }
    static async IAsyncEnumerable<int> Empty() { await Task.Yield(); yield break; }
    IAsyncEnumerable<int> GetInstanceItems(CancellationToken token = default) => GetItemsAsync(token);

    public async Task Compliant_NullForgiving(CancellationToken token)
    {
        await foreach (var item in GetItemsAsync(token)!) // Compliant — '!' does not defeat the [EnumeratorCancellation] exclusion
        {
        }
    }

    public async Task Compliant_NullForgivingInVariable(CancellationToken token)
    {
        var items = GetItemsAsync(token)!;
        await foreach (var item in items) // Compliant
        {
        }
    }

    public async Task Compliant_NullForgivingOnVariable(CancellationToken token)
    {
        var items = GetItemsAsync(token);
        await foreach (var item in items!) // Compliant — '!' on the loop variable does not stop the lookup of the stored producer call
        {
        }
    }

    public async Task Compliant_NullForgivingOnAlias(CancellationToken token)
    {
        var items = GetItemsAsync(token);
        var alias = items!;
        await foreach (var item in alias) // Compliant
        {
        }
    }

    // Known FPs, tracked by NET-5410: only parentheses and '!' are looked through, so the token passed to the call is not found.
    public async Task Noncompliant_FP_ConditionalAccess(WrappedProducerCases other, CancellationToken token) // Secondary
    {
        await foreach (var item in other?.GetInstanceItems(token)) // Noncompliant FP NET-5410
        {
        }
    }

    public async Task Noncompliant_FP_Cast(CancellationToken token) // Secondary
    {
        await foreach (var item in (IAsyncEnumerable<int>)GetItemsAsync(token)) // Noncompliant FP NET-5410
        {
        }
    }

    public async Task Noncompliant_FP_Coalesce(CancellationToken token) // Secondary
    {
        await foreach (var item in GetItemsAsync(token) ?? Empty()) // Noncompliant FP NET-5410
        {
        }
    }

    public async Task Noncompliant_FP_Ternary(CancellationToken token, bool flag) // Secondary
    {
        await foreach (var item in flag ? GetItemsAsync(token) : Empty()) // Noncompliant FP NET-5410
        {
        }
    }
}

// ─── Not an IAsyncEnumerable<T> — duck-typed async-enumerable pattern is out of scope ──

public class DuckTypedAsyncEnumerableCases
{
    public class CustomAsyncEnumerable
    {
        public CustomAsyncEnumerator GetAsyncEnumerator(CancellationToken token = default) => new();
    }

    public class CustomAsyncEnumerator
    {
        public int Current => 0;
        public Task<bool> MoveNextAsync() => Task.FromResult(false);
    }

    public async Task Compliant(CancellationToken token)
    {
        await foreach (var item in new CustomAsyncEnumerable()) // Compliant — does not implement IAsyncEnumerable<T>, out of scope
        {
        }
    }
}

// ─── 'ConfigureAwait(false)' chained with/around 'WithCancellation' — common library idiom (e.g. dotnet/runtime, dotnet/reactive, Azure SDK).
// Both 'WithCancellation' and 'ConfigureAwait' return 'ConfiguredCancelableAsyncEnumerable<T>', which does not implement
// IAsyncEnumerable<T> itself, so the two calls must be unwrapped to reach the real source before the exclusion/type checks apply.

public class ConfigureAwaitCases
{
    public static async IAsyncEnumerable<int> GetItemsAsyncEc([EnumeratorCancellation] CancellationToken token = default) { yield return 1; await Task.Yield(); }

    public async Task Noncompliant_PlainConfigureAwait(CancellationToken token) // Secondary
    {
        await foreach (var item in Producer.GetItemsAsync().ConfigureAwait(false))
        //                                  ^^^^^^^^^^^^^ Noncompliant {{Pass the 'token' to this 'await foreach' via 'WithCancellation' to allow cancellation of the operation.}}
        {
        }
    }

    public async Task Compliant_WithCancellationThenConfigureAwait(CancellationToken token)
    {
        await foreach (var item in Producer.GetItemsAsync().WithCancellation(token).ConfigureAwait(false)) // Compliant — WithCancellation precedes ConfigureAwait
        {
        }
    }

    public async Task Compliant_ConfigureAwaitThenWithCancellation(CancellationToken token)
    {
        await foreach (var item in Producer.GetItemsAsync().ConfigureAwait(false).WithCancellation(token)) // Compliant — ConfigureAwait precedes WithCancellation
        {
        }
    }

    public async Task Compliant_EnumeratorCancellationUnderConfigureAwait(CancellationToken token)
    {
        await foreach (var item in GetItemsAsyncEc(token).ConfigureAwait(false)) // Compliant — [EnumeratorCancellation] parameter wired underneath ConfigureAwait
        {
        }
    }

    public async Task Compliant_UndecoratedParameterUnderConfigureAwait(CancellationToken token)
    {
        await foreach (var item in EnumeratorCancellationCases.GetItemsAsyncUndecorated(token).ConfigureAwait(false)) // Compliant NET-5074 — token passed at the call, underneath ConfigureAwait
        {
        }
    }

    public async Task Compliant_ConfigureAwaitStoredInVariable(CancellationToken token)
    {
        var items = Producer.GetItemsAsync().ConfigureAwait(false); // Compliant — ConfiguredCancelableAsyncEnumerable<T> may already carry a token applied upstream, unlike IAsyncEnumerable<T>
        await foreach (var item in items)
        {
        }
    }
}

// ─── Lookalike 'WithCancellation'/'ConfigureAwait' methods on an unrelated type must not be mistaken for the BCL ones ──

public class LookalikeMethodCases
{
    public class FakeConfiguredAsyncEnumerable : IAsyncEnumerable<int>
    {
        public IAsyncEnumerator<int> GetAsyncEnumerator(CancellationToken token = default) => null;
        public FakeConfiguredAsyncEnumerable WithCancellation(CancellationToken token) => this; // does not actually wire the token
        public FakeConfiguredAsyncEnumerable ConfigureAwait(bool continueOnCapturedContext) => this;
        public FakeConfiguredAsyncEnumerable WithCancellation(TimeSpan timeout) => this;
    }

    public async Task Compliant_LookalikeWithCancellation(CancellationToken token)
    {
        await foreach (var item in new FakeConfiguredAsyncEnumerable().WithCancellation(token)) // Compliant NET-5074 — not the real WithCancellation, but a token is passed to a CancellationToken parameter of the called method
        {
        }
    }

    public async Task Noncompliant_LookalikeWithCancellationWithoutToken(CancellationToken token) // Secondary
    {
        await foreach (var item in new FakeConfiguredAsyncEnumerable().WithCancellation(TimeSpan.Zero)) // Noncompliant — not the real WithCancellation, and no token is passed
        {
        }
    }

    public async Task Noncompliant_LookalikeConfigureAwait(CancellationToken token) // Secondary
    {
        await foreach (var item in new FakeConfiguredAsyncEnumerable().ConfigureAwait(false)) // Noncompliant — not the real TaskAsyncEnumerableExtensions.ConfigureAwait
        {
        }
    }
}

// ─── Static local functions and static lambdas ──────────────────────────────────────────────────────────────────────────
// The token of the enclosing member is reported although a static local function or lambda cannot capture it. The same limitation as S8949 has; the rule description explains how to fix it by adding a parameter.

public class StaticLocalFunctionCases
{
    public async Task Method(CancellationToken token) // Secondary [local, lambda]
    {
        static async Task StaticLocal()
        {
            await foreach (var item in Producer.GetItemsAsync()) // Noncompliant [local]
            {
            }
        }

        Func<Task> staticLambda = static async () =>
        {
            await foreach (var item in Producer.GetItemsAsync()) // Noncompliant [lambda]
            {
            }
        };

        await StaticLocal();
        await staticLambda();
    }
}
