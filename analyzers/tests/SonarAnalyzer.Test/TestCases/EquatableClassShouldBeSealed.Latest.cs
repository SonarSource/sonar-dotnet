using System;

public record R
{
    public bool Equals(R other) => true; // Error [CS8872]
}

public sealed record Q
{
    public bool Equals(Q other) => true; // Compliant
}

public record RecordWithVirtualEquals : IEquatable<RecordWithVirtualEquals> // Compliant
{
    public virtual bool Equals(RecordWithVirtualEquals other) => true;
}

public abstract record RecordWithAbstractEquals : IEquatable<RecordWithAbstractEquals> // Compliant
{
    public abstract bool Equals(RecordWithAbstractEquals other);
}

public record R1(string x); // Compliant
public record R2(string x, string y) : R1(x); // Compliant

public class OpenWithNonVirtualEquals : IEquatable<OpenWithNonVirtualEquals> // Noncompliant {{Seal class 'OpenWithNonVirtualEquals' or implement 'IEqualityComparer<T>' instead.}}
{
    public bool Equals(OpenWithNonVirtualEquals other) => true;
}

public closed class ClosedWithNonVirtualEquals : IEquatable<ClosedWithNonVirtualEquals> // Noncompliant {{Make 'Equals' virtual in class 'ClosedWithNonVirtualEquals' or implement 'IEqualityComparer<T>' instead.}}
{
    public bool Equals(ClosedWithNonVirtualEquals other) => true;
}

public closed class ClosedWithExplicitEquals : IEquatable<ClosedWithExplicitEquals> // Noncompliant {{Implement 'IEqualityComparer<T>' instead.}}
{
    bool IEquatable<ClosedWithExplicitEquals>.Equals(ClosedWithExplicitEquals other) => true;
}

public sealed class SealedWithExplicitEquals : IEquatable<SealedWithExplicitEquals> // Compliant
{
    bool IEquatable<SealedWithExplicitEquals>.Equals(SealedWithExplicitEquals other) => true;
}

public closed class ClosedWithVirtualEquals: IEquatable<ClosedWithVirtualEquals> // Compliant
{
    public virtual bool Equals(ClosedWithVirtualEquals other) => true;
}

public closed class ClosedWithAbstractEquals : IEquatable<ClosedWithAbstractEquals> // Compliant
{
    public abstract bool Equals(ClosedWithAbstractEquals other);
}
