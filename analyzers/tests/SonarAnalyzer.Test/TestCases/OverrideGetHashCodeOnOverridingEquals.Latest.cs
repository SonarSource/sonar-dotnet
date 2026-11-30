public record OverrideOnlyGetHashCode // Compliant - `Equals can't be overridden for records`
{
    public override int GetHashCode()
    {
        return base.GetHashCode();
    }
}

namespace CSharp15
{
    public struct StructOverridesOnlyEquals // Noncompliant
    {
        public override bool Equals(object obj) => true;
    }

    // https://learn.microsoft.com/en-us/dotnet/csharp/language-reference/builtin-types/union
    public union UnionRepro(UnionCaseA, UnionCaseB) // Noncompliant {{This union overrides 'Equals' and should therefore also override 'GetHashCode'.}} NET-4954
    {
        public override bool Equals(object obj) => true;
    }

    public union UnionOverridesOnlyGetHashCode(UnionCaseA, UnionCaseB) // Noncompliant {{This union overrides 'GetHashCode' and should therefore also override 'Equals'.}}
    {
        public override int GetHashCode() => 0;
    }

    public union UnionBothOverridden(UnionCaseA, UnionCaseB)
    {
        public override bool Equals(object obj) => true; // Compliant, GetHashCode is also overridden
        public override int GetHashCode() => 0;
    }

    public union UnionNoOverrides(UnionCaseA, UnionCaseB); // Compliant, the compiler synthesizes neither Equals nor GetHashCode for unions

    public record class UnionCaseA(string Name);
    public record class UnionCaseB(string Name);
}
