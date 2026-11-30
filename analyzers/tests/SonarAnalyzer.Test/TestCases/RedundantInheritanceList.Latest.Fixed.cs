namespace CSharp15
{
    interface IBase { }
    interface IDerived : IBase { }

    public class ClassRedundantInterface : IDerived { } // Fixed
    public union UnionRedundantInterface(UnionCaseA, UnionCaseB) : IDerived { } // Fixed
    public union UnionNonRedundantInterface(UnionCaseA, UnionCaseB) : IDerived { } // Compliant
    public union UnionRedundantInterfaceFirst(UnionCaseA, UnionCaseB) : IDerived { } // Fixed
    public union UnionUnrelatedInterfaces(UnionCaseA, UnionCaseB) : IBase, IOther { } // Compliant
    public union GenericUnionRedundantInterface<T>(UnionCaseA, T) : IDerived { } // Fixed
    public union GenericUnionNonRedundantInterface<T>(UnionCaseA, T) : IDerived { } // Compliant
    public union UnionWithoutBaseList(UnionCaseA, UnionCaseB) { } // Compliant
    public record class UnionCaseA(string Name);
    public record class UnionCaseB(string Name);
    interface IOther { }
}
