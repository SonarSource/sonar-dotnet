
public partial class PartialConstructor
{
    public partial PartialConstructor(int[][] matrix) { } // Noncompliant
}

namespace CSharp15
{
    public partial union PartialUnion { }                           // Compliant, the case types are declared on the other part
    public partial union PartialUnionWithSingleDimensionalArray { } // Compliant
}
