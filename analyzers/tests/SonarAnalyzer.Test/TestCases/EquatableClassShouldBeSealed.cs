using System;

namespace Tests.Diagnostics
{
    public class ClassWithVirtualEquals : IEquatable<ClassWithVirtualEquals> // Compliant
    {
        public virtual bool Equals(ClassWithVirtualEquals other) => true;
    }

    public abstract class ClassWithAbstractEquals : IEquatable<ClassWithAbstractEquals> // Compliant
    {
        public abstract bool Equals(ClassWithAbstractEquals other);
    }

    public abstract class ClassWithNonAbstractEquals : IEquatable<ClassWithAbstractEquals> // Noncompliant {{Make 'Equals' virtual in class 'ClassWithNonAbstractEquals' or implement 'IEqualityComparer<T>' instead.}}
    {
        public bool Equals(ClassWithAbstractEquals other) => true;
    }

    public sealed class SealedClassImplementsIEquatable : IEquatable<SealedClassImplementsIEquatable> // Compliant
    {
        public bool Equals(SealedClassImplementsIEquatable other) => true;
    }

    public class ClassImplementsIEquatable : IEquatable<ClassImplementsIEquatable> // Noncompliant {{Seal class 'ClassImplementsIEquatable' or implement 'IEqualityComparer<T>' instead.}}
//               ^^^^^^^^^^^^^^^^^^^^^^^^^
    {
        public bool Equals(ClassImplementsIEquatable other) => true;
    }

    public class ClassProperlyImplementsIEquatable : IEquatable<ClassProperlyImplementsIEquatable> // Noncompliant
    {
        public bool Equals(ClassProperlyImplementsIEquatable other) => true;
    }

    public class ClassHasEqualsMethod // Noncompliant {{Seal class 'ClassHasEqualsMethod' or implement 'IEqualityComparer<T>' instead.}}
    {
        public bool Equals(ClassHasEqualsMethod other) => true;
    }

    public abstract class AbstractClassHasEqualsMethod // Noncompliant {{Make 'Equals' virtual in class 'AbstractClassHasEqualsMethod' or implement 'IEqualityComparer<T>' instead.}}
    {
        public bool Equals(AbstractClassHasEqualsMethod other) => true;
    }

    public class ComplexClass : IEquatable<ComplexClass>, IEquatable<ClassHasEqualsMethod> // Noncompliant
    {
        public virtual bool Equals(ComplexClass other) => true;
        public bool Equals(ClassHasEqualsMethod other) => true;
    }

    public abstract class BaseClass : IEquatable<BaseClass> // Noncompliant {{Make 'Equals' virtual in class 'BaseClass' or implement 'IEqualityComparer<T>' instead.}}
    {
        public bool Equals(BaseClass other) => false;
    }

    public abstract class AbstractClassWithExplicitEquals : IEquatable<AbstractClassWithExplicitEquals> // Noncompliant {{Implement 'IEqualityComparer<T>' instead.}}
    {
        bool IEquatable<AbstractClassWithExplicitEquals>.Equals(AbstractClassWithExplicitEquals other) => true;
    }

    public class ClassWithExplicitEquals : IEquatable<ClassWithExplicitEquals> // Noncompliant {{Seal class 'ClassWithExplicitEquals' or implement 'IEqualityComparer<T>' instead.}}
    {
        bool IEquatable<ClassWithExplicitEquals>.Equals(ClassWithExplicitEquals other) => true;
    }

    public sealed class SealedClassWithExplicitEquals : IEquatable<SealedClassWithExplicitEquals> // Compliant
    {
        bool IEquatable<SealedClassWithExplicitEquals>.Equals(SealedClassWithExplicitEquals other) => true;
    }

    public abstract class AbstractClassWithExplicitAndNonVirtualEquals : IEquatable<AbstractClassWithExplicitAndNonVirtualEquals> // Noncompliant {{Make 'Equals' virtual in class 'AbstractClassWithExplicitAndNonVirtualEquals' or implement 'IEqualityComparer<T>' instead.}}
    {
        public bool Equals(AbstractClassWithExplicitAndNonVirtualEquals other) => true;
        bool IEquatable<AbstractClassWithExplicitAndNonVirtualEquals>.Equals(AbstractClassWithExplicitAndNonVirtualEquals other) => true;
    }

    public abstract class AbstractClassWithExplicitAndVirtualEquals : IEquatable<AbstractClassWithExplicitAndVirtualEquals> // Compliant
    {
        public virtual bool Equals(AbstractClassWithExplicitAndVirtualEquals other) => true;
        bool IEquatable<AbstractClassWithExplicitAndVirtualEquals>.Equals(AbstractClassWithExplicitAndVirtualEquals other) => true;
    }

    public abstract class AbstractBaseWithEquals : IEquatable<AbstractBaseWithEquals> // Compliant
    {
        public virtual bool Equals(AbstractBaseWithEquals other) => true;
    }

    public abstract class AbstractDerivedReimplementingIEquatable : AbstractBaseWithEquals, IEquatable<AbstractBaseWithEquals> { } // Noncompliant {{Implement 'IEqualityComparer<T>' instead.}}

    public class SubClass : BaseClass { }
    public class SubSubClass : SubClass { }

    public class Foo { }

    public class Bar : Foo, IEquatable<Bar> // Noncompliant
    {
        public bool Equals(Bar other) => false;
    }

    internal class InternalClass : IEquatable<InternalClass> // Compliant because internal
    {
        public bool Equals(InternalClass other) => false;

        private class PrivateClass : IEquatable<PrivateClass> // Compliant because private
        {
            public bool Equals(PrivateClass other) => false;
        }
    }

    // https://github.com/SonarSource/sonar-dotnet/issues/4446
    public abstract class AbstractBase
    {
        public string X { get; set; }
        public override bool Equals(object obj) => obj is AbstractBase ab && Equals(ab);
        private bool Equals(AbstractBase other) => other?.X == this.X;
        public override int GetHashCode() => 0;
    }

    public class Derived : AbstractBase
    {
        public string Y { get; set; }
        public override bool Equals(object obj) => obj is Derived ab && Equals(ab);
        private bool Equals(Derived other) => other.Y == this.Y && base.Equals(other);
        public override int GetHashCode() => 0;
    }
}
