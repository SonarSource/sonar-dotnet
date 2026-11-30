namespace CSharp15
{
    interface IBase { }
    interface IDerived : IBase { }

    public class ClassRedundantInterface : IDerived, IBase { } // Noncompliant
    public union UnionRedundantInterface(UnionCaseA, UnionCaseB) : IDerived, IBase { } // Noncompliant {{'IDerived' implements 'IBase' so 'IBase' can be removed from the inheritance list.}} NET-4959
    public union UnionNonRedundantInterface(UnionCaseA, UnionCaseB) : IDerived { } // Compliant
    public union UnionRedundantInterfaceFirst(UnionCaseA, UnionCaseB) : IBase, IDerived { } // Noncompliant
    public union UnionUnrelatedInterfaces(UnionCaseA, UnionCaseB) : IBase, IOther { } // Compliant
    public union GenericUnionRedundantInterface<T>(UnionCaseA, T) : IDerived, IBase { } // Noncompliant
    public union GenericUnionNonRedundantInterface<T>(UnionCaseA, T) : IDerived { } // Compliant
    public union UnionWithoutBaseList(UnionCaseA, UnionCaseB) { } // Compliant
    public record class UnionCaseA(string Name);
    public record class UnionCaseB(string Name);
    interface IOther { }
}
