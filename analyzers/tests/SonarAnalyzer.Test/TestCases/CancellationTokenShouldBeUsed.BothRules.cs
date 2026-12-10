using System.Collections.Generic;
using System.Runtime.CompilerServices;
using System.Threading;
using System.Threading.Tasks;

// S8949 and S9426 are both enabled for this file. A call to a producer that can take the token is reported by S8949 only, S9426 stays silent (NET-5213).
public class DecoratedProducerCases
{
    static async IAsyncEnumerable<int> GetItemsAsync([EnumeratorCancellation] CancellationToken token = default) { yield return 1; await Task.Yield(); }

    public async Task M(CancellationToken token) // Secondary [flow1]
    {
        await foreach (var item in GetItemsAsync()) // Noncompliant [flow1] {{Pass the 'token' to this method to allow cancellation of the operation, or use 'CancellationToken.None' to opt out explicitly.}}
        {
        }
    }
}

// A token overload exists: S8949 suggests passing the token, S9426 stays silent.
public class OverloadedProducerCases
{
    static async IAsyncEnumerable<int> GetItemsOverloaded() { yield return 1; await Task.Yield(); }
    static async IAsyncEnumerable<int> GetItemsOverloaded([EnumeratorCancellation] CancellationToken token) { yield return 1; await Task.Yield(); }

    public async Task M(CancellationToken token) // Secondary [flow3]
    {
        await foreach (var item in GetItemsOverloaded()) // Noncompliant [flow3] {{Pass the 'token' to this method to allow cancellation of the operation, or use 'CancellationToken.None' to opt out explicitly.}}
        {
        }
    }
}

// The producer calls itself: the token overload is the owning method, and the call below goes to the overload without a token.
// Forwarding the token would turn the call into a direct recursion into the owning method, so S8949 does not suggest it. S9426 still has to report.
public class NewRecursionCases
{
    public static IAsyncEnumerable<int> Walk(int depth) => Walk(depth, default);

    public static async IAsyncEnumerable<int> Walk(int depth, [EnumeratorCancellation] CancellationToken token) // Secondary
    {
        if (depth > 0)
        {
            await foreach (var item in Walk(depth - 1)) // Noncompliant {{Pass the 'token' to this 'await foreach' via 'WithCancellation' to allow cancellation of the operation.}}
            {
                yield return item;
            }
        }
    }
}

// The producer already calls itself without the token: forwarding the token introduces no new recursion, so S8949 reports and S9426 stays silent.
public class ExistingRecursionCases
{
    public static async IAsyncEnumerable<int> Walk(int depth, [EnumeratorCancellation] CancellationToken token = default) // Secondary [flow5]
    {
        if (depth > 0)
        {
            await foreach (var item in Walk(depth - 1)) // Noncompliant [flow5] {{Pass the 'token' to this method to allow cancellation of the operation, or use 'CancellationToken.None' to opt out explicitly.}}
            {
                yield return item;
            }
        }
    }
}

// A bare 'default' passes nothing: S8949 reports it and S9426 stays silent.
public class DefaultTokenCases
{
    static async IAsyncEnumerable<int> GetItemsAsync([EnumeratorCancellation] CancellationToken token = default) { yield return 1; await Task.Yield(); }

    public async Task M(CancellationToken token) // Secondary [flow7]
    {
        await foreach (var item in GetItemsAsync(default)) // Noncompliant [flow7] {{Pass the 'token' instead of 'default' to allow cancellation of the operation, or use 'CancellationToken.None' to opt out explicitly.}}
        {
        }
    }
}

// The same for WithCancellation(default) on a sequence that is not a producer call.
public class DefaultWithCancellationCases
{
    public async Task M(IAsyncEnumerable<int> items, CancellationToken token) // Secondary [flow9]
    {
        await foreach (var item in items.WithCancellation(default)) // Noncompliant [flow9] {{Pass the 'token' instead of 'default' to allow cancellation of the operation, or use 'CancellationToken.None' to opt out explicitly.}}
        {
        }
    }
}

// The producer call is stored in a variable: S8949 reports the call, S9426 follows the variable and stays silent.
public class StoredInVariableCases
{
    static async IAsyncEnumerable<int> GetItemsAsync([EnumeratorCancellation] CancellationToken token = default) { yield return 1; await Task.Yield(); }

    public async Task M(CancellationToken token) // Secondary [flow12]
    {
        var items = GetItemsAsync(token);
        items = GetItemsAsync(); // Noncompliant [flow12] {{Pass the 'token' to this method to allow cancellation of the operation, or use 'CancellationToken.None' to opt out explicitly.}}
        await foreach (var item in items)
        {
        }
    }
}

// Known limitation: S9426 cannot tell which value 'items' holds after the branch, so both rules report.
public class ConditionalReassignmentCases
{
    static async IAsyncEnumerable<int> GetItemsAsync([EnumeratorCancellation] CancellationToken token = default) { yield return 1; await Task.Yield(); }

    public async Task M(CancellationToken token, bool flag) // Secondary [flow13, flow14]
    {
        var items = GetItemsAsync(token);
        if (flag)
        {
            items = GetItemsAsync(); // Noncompliant [flow13] {{Pass the 'token' to this method to allow cancellation of the operation, or use 'CancellationToken.None' to opt out explicitly.}}
        }
        await foreach (var item in items) // Noncompliant [flow14] {{Pass the 'token' to this 'await foreach' via 'WithCancellation' to allow cancellation of the operation.}}
        {
        }
    }
}

// Suppressing S8949 at the call also silences S9426: S9426 only checks that S8949 is enabled. A severity of 'silent' (Hidden) counts as enabled, so it silences S9426 too.
public class SuppressedS8949Cases
{
    static async IAsyncEnumerable<int> GetItemsAsync([EnumeratorCancellation] CancellationToken token = default) { yield return 1; await Task.Yield(); }

    public async Task M(CancellationToken token)
    {
#pragma warning disable S8949
        await foreach (var item in GetItemsAsync())
        {
        }
#pragma warning restore S8949
    }
}

// A producer call under '!' is reported by S8949 only as well (NET-5213).
public class WrappedProducerCases
{
    static async IAsyncEnumerable<int> GetItemsAsync([EnumeratorCancellation] CancellationToken token = default) { yield return 1; await Task.Yield(); }

    public async Task M(CancellationToken token) // Secondary [flow16, flow17]
    {
        await foreach (var item in GetItemsAsync()!) // Noncompliant [flow16] {{Pass the 'token' to this method to allow cancellation of the operation, or use 'CancellationToken.None' to opt out explicitly.}}
        {
        }
        var items = GetItemsAsync()!; // Noncompliant [flow17] {{Pass the 'token' to this method to allow cancellation of the operation, or use 'CancellationToken.None' to opt out explicitly.}}
        await foreach (var item in items)
        {
        }
    }

    public async Task StoredVariableNullForgiving(CancellationToken token) // Secondary [flow26]
    {
        var items = GetItemsAsync(); // Noncompliant [flow26] {{Pass the 'token' to this method to allow cancellation of the operation, or use 'CancellationToken.None' to opt out explicitly.}}
        await foreach (var item in items!)
        {
        }
    }
}

// Known limitation (FP NET-5410): S9426 does not look through casts, '?.' or expressions with several operands ('??', '?:'), so both rules report the same loop.
// Applying S8949's fix to the call does not clear the S9426 issue either.
public class KnownLimitationCases
{
    static async IAsyncEnumerable<int> GetItemsAsync([EnumeratorCancellation] CancellationToken token = default) { yield return 1; await Task.Yield(); }
    static async IAsyncEnumerable<int> Empty() { await Task.Yield(); yield break; }
    IAsyncEnumerable<int> GetInstanceItems(CancellationToken token = default) => GetItemsAsync(token);

    public async Task M(KnownLimitationCases other, CancellationToken token, bool flag) // Secondary [flow18, flow19, flow20, flow21, flow22, flow23, flow24, flow25]
    {
        await foreach (var item in other?.GetInstanceItems()) // Noncompliant [flow18, flow19] FP NET-5410
        {
        }
        await foreach (var item in (IAsyncEnumerable<int>)GetItemsAsync()) // Noncompliant [flow20, flow21] FP NET-5410
        {
        }
        await foreach (var item in GetItemsAsync() ?? Empty()) // Noncompliant [flow22, flow23] FP NET-5410
        {
        }
        await foreach (var item in flag ? GetItemsAsync() : Empty()) // Noncompliant [flow24, flow25] FP NET-5410
        {
        }
    }
}
