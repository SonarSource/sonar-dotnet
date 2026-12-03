using System.Collections.Generic;
using System.Threading.Tasks;

// Repro for https://github.com/SonarSource/sonar-dotnet/issues/6779
class Repro_FN_6779
{
    class SomeService
    {
        public ValueTask DoThing1() => ValueTask.CompletedTask;
        public ValueTask DoThing2() => ValueTask.CompletedTask;
    }

    class Consumer
    {
        public async Task ConsumeTasks()
        {
            var service = new SomeService();

            var thing1 = service.DoThing1().AsTask(); // Compliant https://sonarsource.atlassian.net/browse/NET-1847
            var thing2 = service.DoThing2().AsTask();
        }
    }
}


// Repro for https://github.com/SonarSource/sonar-dotnet/issues/9661
class Test
{
    static ValueTask<string> MethodAsync(ValueTask<string> task) =>
        task.IsCompletedSuccessfully
            ? ValueTask.FromResult<string>(task.Result) // Noncompliant, FP
            : AnotherMethodAsync(task);

    static async ValueTask<string> AnotherMethodAsync(ValueTask<string> task) =>
        await task;
}

class ReproMissedConsumptions
{
    private ValueTask<int> field1, field2, field3, field4;

    async Task ConfigureAwaitTwice(ValueTask<int> vt)
    {
        await vt.ConfigureAwait(false);                 // Noncompliant https://sonarsource.atlassian.net/browse/NET-5305
//            ^^
        await vt.ConfigureAwait(false);
//            ^^ Secondary
    }

    async Task ConfigureAwaitOnce(ValueTask<int> vt)
    {
        await vt.ConfigureAwait(false);                 // Compliant
    }

    async Task AwaitThenConfigureAwait(ValueTask<int> vt)
    {
        await vt;                                       // Noncompliant https://sonarsource.atlassian.net/browse/NET-5305
        await vt.ConfigureAwait(false);                 // Secondary
    }

    async Task ConfigureAwaitThenAsTask(ValueTask vt)
    {
        await vt.ConfigureAwait(true);                  // Noncompliant
        _ = vt.AsTask();                                // Secondary
    }

    async Task ConfigureAwaitOnFieldTwice()
    {
        await this.field3.ConfigureAwait(false);        // Noncompliant
//                 ^^^^^^
        await field3.ConfigureAwait(false);             // Secondary
    }

    async Task ConfigureAwaitOnDifferentFields()
    {
        await field3.ConfigureAwait(false);             // Compliant
        await field4.ConfigureAwait(false);             // Compliant
    }

    async Task StoredConfiguredAwaitableTwice(ValueTask<int> vt)
    {
        var configured = vt.ConfigureAwait(false);
        await configured;                               // Noncompliant
        await configured;                               // Secondary
    }

    async Task StoredConfiguredAwaitableOnce(ValueTask<int> vt)
    {
        var configured = vt.ConfigureAwait(false);
        await configured;                               // Compliant
    }

    async Task ConfigureAwaitOnFreshValueTasks()
    {
        await Create().ConfigureAwait(false);           // Compliant, each call returns a new ValueTask
        await Create().ConfigureAwait(false);
    }

    async Task ConfigureAwaitOnTaskTwice(Task<int> task)
    {
        await task.ConfigureAwait(false);               // Compliant, a Task can be awaited many times
        await task.ConfigureAwait(false);
    }

    int ConfiguredGetResult(ValueTask<int> vt) =>
        vt.ConfigureAwait(false).GetAwaiter().GetResult();  // Noncompliant https://sonarsource.atlassian.net/browse/NET-5305
//      ^^

    int ConfiguredGetResultWhenCompleted(ValueTask<int> vt)
    {
        if (vt.IsCompletedSuccessfully)
        {
            return vt.ConfigureAwait(false).GetAwaiter().GetResult();   // Compliant
        }
        return 0;
    }

    int NullForgivingLocal(ValueTask<int> vt) => vt!.Result;                    // Noncompliant https://sonarsource.atlassian.net/browse/NET-5306
//                                               ^^
    int NullForgivingField() => this.field1!.Result;                            // Noncompliant https://sonarsource.atlassian.net/browse/NET-5306
//                                   ^^^^^^
    int NullForgivingAwaiter() => this.field2!.GetAwaiter().GetResult();        // Noncompliant https://sonarsource.atlassian.net/browse/NET-5306
//                                     ^^^^^^

    int NullForgivingWhenCompleted(ValueTask<int> vt)
    {
        if (vt!.IsCompletedSuccessfully)
        {
            return vt!.Result;                          // Compliant
        }
        return 0;
    }

    async Task NullForgivingAwaitTwice(ValueTask<int> vt)
    {
        await vt!;                                      // Noncompliant
        await (vt);                                     // Secondary
    }

    async Task NullForgivingAwaitOnce(ValueTask<int> vt)
    {
        await vt!;                                      // Compliant
    }

    static ValueTask<int> Create() => new ValueTask<int>(42);
}

class PropertyReceivers
{
    ValueTask AutoProperty { get; } = ValueTask.CompletedTask;
    ValueTask FieldKeywordProperty { get => field; set => field = value; }
    ValueTask Computed => ValueTask.CompletedTask;
    ValueTask<int> ComputedWithResult => new ValueTask<int>(42);

    async Task AutoPropertyTwice()
    {
        await this.AutoProperty;                        // Noncompliant
        await this.AutoProperty;                        // Secondary
    }

    async Task AutoPropertyOnce()
    {
        await this.AutoProperty;                        // Compliant
    }

    async Task FieldKeywordPropertyTwice()
    {
        await this.FieldKeywordProperty;                // Noncompliant
        await FieldKeywordProperty;                     // Secondary
    }

    async Task ComputedTwice()
    {
        await this.Computed;                            // Compliant, the getter returns a new ValueTask each time
        await this.Computed;
    }

    void ComputedAsTaskTwice()
    {
        _ = Computed.AsTask();                          // Compliant
        _ = Computed.AsTask();
    }

    int ComputedResult() => ComputedWithResult.Result;  // Compliant

    async Task AutoPropertyOnOtherObjectTwice(Worker a)
    {
        await a.Done;                                   // Noncompliant
        await a.Done;                                   // Secondary
    }

    async Task ComputedOnOtherObjectTwice(Worker a)
    {
        await a.Completion;                             // Compliant
        await a.Completion;
    }

    async Task AutoPropertyOnDifferentObjects(Worker a, Worker b)
    {
        await a.Done;                                   // Noncompliant FP, tracking is per symbol, not per instance
        await b.Done;                                   // Secondary FP
    }

    class Worker
    {
        public ValueTask Done { get; set; }
        public ValueTask Completion => new ValueTask(Task.Delay(1));
    }
}


namespace CSharp14
{
    public class NullConditionalAssignment
    {
        async Task Method()
        {
            var a = new Tester();
            ValueTask<int> NonCompliant = new ValueTask<int>(42);

            a?.Test = await NonCompliant;   // Noncompliant
            a?.Test = await NonCompliant;   // Secondary

            ValueTask<int> Compliant = new ValueTask<int>(42);
            a?.Test = await Compliant;     // Compliant
        }

        public class Tester
        {
            public int Test;
        }
    }
}

namespace CSharp15
{
    public static class ValueTaskExtensions
    {
        extension(ValueTask<int> task)
        {
            public Task<int> Property
            {
                get
                {
                    var first = task.AsTask();  // Noncompliant
                    return task.AsTask();       // Secondary
                }
            }

            public Task<int> this[int index]
            {
                get
                {
                    var first = task.AsTask();  // Noncompliant https://sonarsource.atlassian.net/browse/NET-4912
                    return task.AsTask();       // Secondary
                }
            }

            public Task<int> ConsumedOnce => task.AsTask();     // Compliant

            public int ResultIfCompleted
            {
                get
                {
                    if (task.IsCompletedSuccessfully)           // Compliant
                    {
                        return task.Result;                     // Compliant
                    }
                    return 0;
                }
            }

            public Task<int> this[string key] => task.AsTask(); // Compliant

            public int this[long index]
            {
                get
                {
                    if (task.IsCompletedSuccessfully)
                    {
                        return task.Result;                     // Compliant
                    }
                    return 0;
                }
            }
        }
    }
}
