namespace Tests.Diagnostics
{
    public interface IFace
    {
        static virtual void Method1(int[,] a) { } //Noncompliant

        static abstract void Method2(int[,] a); //Noncompliant
    }

    public class PublicMethodWithMultidimensionalArray : IFace
    {
        public static void Method1(int[,] a) { } // Compliant

        public static void Method2(int[,] a) { } // Compliant
    }
}

// https://github.com/SonarSource/sonar-dotnet/issues/8083
namespace Repro_8083
{
    using IntMatrix = int[][];

    public class PrimaryConstructors
    {
        public class C0(int[] a);            // Compliant
        public class C1(int[][] a);          // Noncompliant, the ctor is publicly exposed
        public class C2(int[,] a);           // Noncompliant
        public class C3(params int[] a);     // Compliant, params of int
        public class C4(params int[][][] a); // Noncompliant, params of int[][]
        public class C5(int i);              // Compliant, not a multi-dimensional array
        public class C6(params int[][] a);   // Compliant
    }

    public class Aliases(IntMatrix a)                    // Noncompliant
    {
        public Aliases(IntMatrix a, int i) : this(a) { } // Noncompliant

        public void AMethod1(IntMatrix a) { }            // Noncompliant
        public void AMethod2(params IntMatrix a) { }     // Compliant
    }
}

// https://github.com/SonarSource/sonar-dotnet/issues/8100
namespace Repro_8100
{
    public class InlineArrays
    {
        public void AMethod1(Buffer[] a) { }          // FN, Buffer[] is 2-dimensional
        public void AMethod1(Buffer[,] a) { }         // Noncompliant, Buffer[,] is 3-dimensional
        public void AMethod2(params Buffer[] a) { }   // Compliant, params of Buffer
        public void AMethod3(params Buffer[][] a) { } // FN, params of Buffer[]
    }

    [System.Runtime.CompilerServices.InlineArray(10)]
    public struct Buffer
    {
        int arrayItem;
    }
}

public static class Extensions
{
    extension(string s)
    {
        public void Noncompliant(int[][] matrix) // Noncompliant
        {

        }

        public void Compliant(int[] array) { }
        public static void StaticNoncompliant(int[][] matrix) { } // Noncompliant
        public static void StaticCompliant(int[] array) { }
    }

    extension(int[][] matrix)
    {
        public void ReceiverIsNotChecked(int i) { }              // Compliant, like the receiver of a classic extension method
        public void ParameterAfterReceiver(int[,] other) { }     // Noncompliant
        public static void StaticReceiverIsNotChecked(int i) { } // Compliant
    }
}

public partial class PartialConstructor
{
    public partial PartialConstructor(int[][] matrix);
}

namespace CSharp15
{
    public union UnionWithMultidimensionalArrayCaseType(int[,], string); // Noncompliant {{Make this constructor private or simplify its parameters to not use multidimensional/jagged arrays.}} NET-4958
//               ^^^^^^^^^^^^^^^^^^^^^^^^^^^^^^^^^^^^^^
    public union UnionWithSingleDimensionalArrayCaseType(int[], string); // Compliant, not a multi-dimensional array

    public union UnionWithMultidimensionalArrayAsLastCaseType(string, int[,]); // Noncompliant
    public union UnionWithSingleDimensionalArrayAsLastCaseType(string, int[]); // Compliant

    public union UnionWithJaggedArrayCaseType(int[][], string);                // Noncompliant
    public union UnionWithOnlyMultidimensionalArrayCaseTypes(int[,], int[][]); // Noncompliant, reported once

    public union GenericUnionWithMultidimensionalArrayCaseType<T>(T, T[,]);    // Noncompliant
    public union GenericUnionWithSingleDimensionalArrayCaseType<T>(T, T[]);    // Compliant

    internal union InternalUnionWithMultidimensionalArrayCaseType(int[,], string); // Compliant, not publicly accessible

    public union UnionWithExplicitConstructors(string, int)                     // Compliant, the explicit constructors are reported on their own
    {
        public UnionWithExplicitConstructors(int[,] matrix, int i) : this(i) { } // Noncompliant
        public UnionWithExplicitConstructors(int[] array, int i) : this(i) { }   // Compliant
    }

    public class Container
    {
        public union NestedPublicUnion(string, int[,]);   // Noncompliant
        private union NestedPrivateUnion(string, int[,]); // Compliant, not publicly accessible
    }

    public partial union PartialUnion(int[,], string);                          // Noncompliant, reported only on the part declaring the case types
    public partial union PartialUnionWithSingleDimensionalArray(int[], string); // Compliant
}
