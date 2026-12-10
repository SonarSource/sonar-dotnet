using System;
using System.Collections.Generic;

namespace AppendedNamespaceForConcurrencyTest.MyLibrary
{
    class A
    {
        public void Method_01(int count) { }

        public void Method_02(int count) { }

        public void Method_03(int count) { }

        protected void Method_04(int count) { }

        public void Method_05(int count, string foo, params object[] args) { }

        public void Method_06<T>(T count) { }

        public virtual void Method_07(int count) { }

        public virtual void Method_08(int count) { }

        public void Method_09(int count) { }

        // No method 10

        public void Method_11<T>(int count) { }

        public void Method_12<T, V>(T obj, V obj2) { }

        public void Method_13<T, V>(T obj, IEnumerable<V> obj2) { }

        public void Method_14(int count) { }

        public void Method_15(out int count) { count = 2; }

        public void Method_16(ref int count) { }

        public virtual void Method_17(int count) { }


        public int Property_01 { get; set; }

        public int Property_02 { get; set; }

        public int Property_03 { get; private set; }

        public int Property_04 { get; }

        public int Property_05 { get; set; }

        public int Property_06 { get; set; }

        public virtual int Property_07 { get; set; }

        public virtual int Property_08 { get; set; }

        public virtual int Property_09 { get; set; }

        public int Property_10 { get; set; }
    }

    class B : A
    {
    }

    class C : B
    {
        private void Method_01(int count) { } // Noncompliant {{This member hides 'AppendedNamespaceForConcurrencyTest.MyLibrary.A.Method_01(int)'. Make it non-private, rename it or seal the class.}}
//                   ^^^^^^^^^

        protected void Method_02(int count) { } // Noncompliant

        void Method_03(int count) { } // Noncompliant

        private void Method_04(int count) { } // Noncompliant

        private void Method_05(int something, string something2, params object[] someArgs) { } // Noncompliant

        private void Method_06<T>(T count) { } // Noncompliant

        // Error@+1 [CS0621]
        private virtual void Method_07(int count) { }  // Noncompliant

        // Error@+1 [CS0621,CS0507]
        private override void Method_08(int count) { } // Noncompliant

        private new void Method_09(int count) { }

        private void Method_10(int count) { }

        private void Method_11<V>(int count) { } // Noncompliant

        private void Method_12<V, T>(T obj, V obj2) { } // Compliant NET-1621, different signature: the type parameters are swapped

        private void Method_13<V, T>(T obj, IEnumerable<T> obj2) { } // Compliant NET-1621, different signature: the type parameters are swapped

        private void Method_14(int count) { } // Noncompliant

        private void Method_15(int count) { }

        private void Method_16(out int count) { count = 2; }

        // Error@+1 [CS0621,CS0507]
        private override void Method_17(int count) { } // Noncompliant


        private int Property_01 { get; set; } // Noncompliant

        public int Property_02 { private get; set; } // Noncompliant

        private int Property_03 { get; set; } // Noncompliant

        public int Property_04 { get; private set; }

        public int Property_05 { get; } // Noncompliant

        private int Property_06 { get; } // Noncompliant

        int i;

        // Note this cannot be auto-property, as it is a compiler error.
        public override int Property_07 { get { return i; } }

        // Error@+1 [CS0507] - cannot change modifier
        public override int Property_08 { get { return i; } private set { i = value; } } // Noncompliant

        public override int Property_09 { get; } // Error [CS8080].

        private string Property_10 { get; set; } // Noncompliant, return type is irrelevant for method resolution
    }

    class Foo
    {
        public void Method_01(int count) { }
    }

    sealed class Bar : Foo
    {
        private void Method_01(int count) { }
    }
}

namespace AppendedNamespaceForConcurrencyTest.OtherNamespace
{
    public class Class1
    {
        internal void SomeMethod(string s) { }
    }

    public class Class2 : Class1
    {
        private void SomeMethod(string s) { } // Noncompliant
    }
}

namespace AppendedNamespaceForConcurrencyTest.SomeNamespace
{
    public class Class3 : AppendedNamespaceForConcurrencyTest.OtherNamespace.Class1
    {
        private void SomeMethod(string s) { }
    }
}

namespace AppendedNamespaceForConcurrencyTest.FalsePositiveOnIndexers
{
    public class BaseClass
    {
        public int this[int index]
        {
            get { return index; }
            set { }
        }
    }

    public class DescendantClass : BaseClass
    {
        public int this[string name] // Compliant, parameters are of different types
        {
            get { return name.Length; }
        }
    }
}

namespace AppendedNamespaceForConcurrencyTest.Repro_1621
{
    public class Outer<T>
    {
        public class Inner { }
    }

    public class BaseClass
    {
        protected virtual void Nested(Dictionary<string, List<int>> x) { }
        protected virtual void Arrays(IEnumerable<int[]> x) { }
        protected virtual void Tuples((int, string) x) { }
        protected virtual void NestedType(Outer<int>.Inner x) { }
        protected virtual void Swapped<T, U>(T first, U second) { }
        protected virtual void Renamed<T, U>(T first, U second) { }
        protected virtual int this[IEnumerable<int> index] => 0;
    }

    public class DerivedDifferent : BaseClass
    {
        private void Nested(Dictionary<string, List<string>> x) { }     // Compliant NET-1621
        private void Arrays(IEnumerable<string[]> x) { }                // Compliant NET-1621
        private void Tuples((int, int) x) { }                           // Compliant NET-1621
        private void NestedType(Outer<string>.Inner x) { }              // Compliant NET-1621
        private void Swapped<T, U>(U first, T second) { }               // Compliant NET-1621, the type parameters are swapped
        private int this[IEnumerable<string> index] => 0;               // Compliant NET-1621
    }

    public class DerivedSame : BaseClass
    {
        private void Nested(Dictionary<string, List<int>> x) { }        // Noncompliant
        private void Arrays(IEnumerable<int[]> x) { }                   // Noncompliant
        private void Tuples((int, string) x) { }                        // Noncompliant
        private void NestedType(Outer<int>.Inner x) { }                 // Noncompliant
        private void Renamed<A, B>(A first, B second) { }               // Noncompliant
        private int this[IEnumerable<int> index] => 0;                  // Noncompliant
    }
}

namespace AppendedNamespaceForConcurrencyTest.DynamicAsObject
{
    public class BaseClass
    {
        protected virtual void Top(object x) { }
        protected virtual void Nested(IEnumerable<object> x) { }
        protected virtual void Arrays(object[] x) { }
    }

    public class DerivedClass : BaseClass
    {
        // FN NET-5379: dynamic is the same type as object in a signature, so these hide the base members. They are reported once IsStructurallyEquivalentTo handles it, then this test needs updating.
        private void Top(dynamic x) { }                 // Compliant
        private void Nested(IEnumerable<dynamic> x) { } // Compliant
        private void Arrays(dynamic[] x) { }            // Compliant
    }
}
