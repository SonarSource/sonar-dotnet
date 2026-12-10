using System;
using System.Collections.Generic;

namespace Tests.Diagnostics
{
    public interface IMyInterface
    {
        void Print2(string[] messages);
        void Print2(string[] messages, string delimiter = "\n");// Noncompliant;
//                                     ^^^^^^^^^^^^^^^^^^^^^^^
    }

    public class MyBase
    {
        public virtual void Print3(string[] messages) { }
        public virtual void Print3(string[] messages, string delimiter = "\n") { }// Noncompliant {{This method signature overlaps the one defined on line 15, the default parameter value can't be used.}}
    }

    public partial class MethodOverloadOptionalParameter : MyBase, IMyInterface
    {
        public override void Print3(string[] messages) { }
        public override void Print3(string[] messages, string delimiter = "\n") { }// Compliant; comes from base class

        public void Print2(string[] messages) { }
        public void Print2(string[] messages, string delimiter = "\n") { } // Compliant; comes from interface

        partial void Print(string[] messages);

        partial void Print(string[] messages) { }

        void Print(string[] messages, string delimiter = "\n") {} // Noncompliant;
        void Print(string[] messages,
            string delimiter = "\n", // Noncompliant {{This method signature overlaps the one defined on line 29, the default parameter value can only be used with named arguments.}}
            string b = "a" // Noncompliant {{This method signature overlaps the one defined on line 31, the default parameter value can't be used.}}
            ) {}
    }

    public interface MyType
    {
        void Print(string messages, int num, object something);

        void Print(string messages, int num = 0, object something = null); // Error [CS0111] - Already contains member with same params
    }

    public interface Generics
    {
        void Foo<T>(string[] messages);
        void Foo<T>(string[] messages, string delimiter = "\n"); // Noncompliant

        void Foo2(string[] messages);
        void Foo2<T>(string[] messages, string delimiter = "\n");

        void Foo3<T>(T messages);
        void Foo3<V>(V messages, string delimiter = "\n"); // Noncompliant

        void Foo4<T>(IEnumerable<T> messages);
        void Foo4<V>(IEnumerable<V> messages, string delimiter = "\n"); // Noncompliant

        void Foo5<T>(IEnumerable<T> messages);
        void Foo5<MyType>(MyType messages);
        void Foo5(MyType messages, string delimiter = "\n");

        void Foo6<T>(KeyValuePair<T, int> ids);
        void Foo6<U>(KeyValuePair<U, string> messages, string delimiter = "\n");

        void Foo7<T>(KeyValuePair<KeyValuePair<T, int>, string> ids);
        void Foo7<U>(KeyValuePair<KeyValuePair<U, string>, string> messages, string delimiter = "\n");

        void Foo8<T>(KeyValuePair<KeyValuePair<T, int>, string> ids);
        void Foo8<U>(KeyValuePair<KeyValuePair<U, int>, string> messages, string delimiter = "\n"); // Noncompliant

        void Foo9<T>(T[] messages);
        void Foo9<T>(T[] messages, string delimiter = "\n"); // Noncompliant NET-5264

        void Foo10<T>(T[][] messages);
        void Foo10<V>(V[][] messages, string delimiter = "\n"); // Noncompliant NET-5264

        void Foo11<T>(T[,] messages);
        void Foo11<V>(V[,] messages, string delimiter = "\n"); // Noncompliant NET-5264

        void Foo12<T>(List<T[]> messages);
        void Foo12<V>(List<V[]> messages, string delimiter = "\n"); // Noncompliant NET-5264

        void Foo13<T>(T[] messages);
        void Foo13<V>(V[,] messages, string delimiter = "\n"); // Compliant, different array rank

        void Foo14<T>(T[] messages);
        void Foo14<V>(string[] messages, string delimiter = "\n"); // Compliant, string[] is not V[]

        void Foo15<T>(T[] messages);
        void Foo15<V>(V[][] messages, string delimiter = "\n"); // Compliant, different nesting depth

        void Foo16<T, U>(T first, U second);
        void Foo16<T, U>(U first, T second, string delimiter = "\n"); // Compliant NET-5264, the type parameters are swapped

        void Foo17<T, U>(T[] first, U second);
        void Foo17<T, U>(U[] first, T second, string delimiter = "\n"); // Compliant NET-5264, the type parameters are swapped

        void Foo18<T>(Outer<T>.Inner messages);
        void Foo18<V>(Outer<V>.Inner messages, string delimiter = "\n"); // Noncompliant NET-5264

        void Foo19<T>(Outer<T>.Inner messages);
        void Foo19<V>(Outer<int>.Inner messages, string delimiter = "\n"); // Compliant NET-5264, the containing type differs

        // FN NET-5379: dynamic is the same type as object in a signature, so these overlap. They are reported once IsStructurallyEquivalentTo handles it, then this test needs updating.
        void FooDynamic1(object messages);
        void FooDynamic1(dynamic messages, string delimiter = "\n"); // Compliant

        void FooDynamic2(object[] messages);
        void FooDynamic2(dynamic[] messages, string delimiter = "\n"); // Compliant

        void FooDynamic3(IEnumerable<object> messages);
        void FooDynamic3(IEnumerable<dynamic> messages, string delimiter = "\n"); // Compliant
    }

    public class Outer<T>
    {
        public class Inner { }
    }

    // The default of the longer overload is reachable when a call can only bind to it
    public class RefKindOverloads
    {
        public void ByRef(int x) { }
        public void ByRef(ref int x, int y = 0) { } // Compliant NET-5264, ByRef(ref v) binds here and uses the default

        public void ByOut(int x) { }
        public void ByOut(out int x, int y = 0) { x = 0; } // Compliant NET-5264, ByOut(out v) binds here and uses the default

        public void ByIn(int x) { }
        public void ByIn(in int x, int y = 0) { } // Compliant NET-5264, ByIn(in v) binds here and uses the default

        public void RefToValue(ref int x) { }
        public void RefToValue(int x, int y = 0) { } // Compliant NET-5264, RefToValue(v) binds here and uses the default

        public void OutToValue(out int x) { x = 0; }
        public void OutToValue(int x, int y = 0) { } // Compliant NET-5264, OutToValue(v) binds here and uses the default

        public void RefToOut(ref int x) { }
        public void RefToOut(out int x, int y = 0) { x = 0; } // Compliant NET-5264, RefToOut(out v) binds here and uses the default

        public void InToOut(in int x) { }
        public void InToOut(out int x, int y = 0) { x = 0; } // Compliant NET-5264, InToOut(out v) binds here and uses the default

        public void RefToIn(ref int x) { }
        public void RefToIn(in int x, int y = 0) { } // Compliant NET-5264, RefToIn(v) binds here and uses the default

        public void OutToRef(out int x) { x = 0; }
        public void OutToRef(ref int x, int y = 0) { } // Compliant NET-5264, OutToRef(ref v) binds here and uses the default

        public void OutToIn(out int x) { x = 0; }
        public void OutToIn(in int x, int y = 0) { } // Compliant NET-5264, OutToIn(v) binds here and uses the default

        public void SameRef(ref int x) { }
        public void SameRef(ref int x, int y = 0) { } // Noncompliant

        public void SameOut(out int x) { x = 0; }
        public void SameOut(out int x, int y = 0) { x = 0; } // Noncompliant

        public void SameIn(in int x) { }
        public void SameIn(in int x, int y = 0) { } // Noncompliant

        public void InTakesValue(in int x) { }
        public void InTakesValue(int x, int y = 0) { } // Noncompliant, InTakesValue(v) binds to the first overload
    }

    public interface IInterfaceWithDefaultImpl
    {
        void Print2(string[] messages)
        {
        }

        void Print2(string[] messages, string delimiter = "\n") // Noncompliant;
//                                     ^^^^^^^^^^^^^^^^^^^^^^^
        {
        }
    }

    public class Sample { }

    public class SampleWithMethod
    {
        public void Method(string[] messages) { }
    }

    public static class ClassicExtensions
    {
        public static void Method(this Sample sample, string[] messages) { }
        public static void Method(this Sample sample, string[] messages, string delimiter = "\n") { } // Noncompliant

        public static void Method(this SampleWithMethod sample, string[] messages, string delimiter = "\n") { }
    }
}
