using System;

public struct StructWithoutIEquatable // Noncompliant
{
}

public struct StructWithIEquatable : IEquatable<StructWithIEquatable> // Compliant
{
    public bool Equals(StructWithIEquatable other) => true;
}

// Compliant - by design: a union declaration is a plain struct without generated equality members, and it boxes its case values anyway.
// https://github.com/dotnet/csharplang/blob/22b70ffc81e372011ecd0b9807d27ce01e90a521/proposals/csharp-15.0/unions.md#resolved-is-union-declaration-a-record
public union UnionWithoutIEquatable(UnionCaseA, UnionCaseB);

public record class UnionCaseA(string Name);
public record class UnionCaseB(string Name);
