using System;
using System.Numerics;
using System.Runtime.InteropServices;

public class EqualityOnFloatingPoint
{
    bool HalfEqual(Half first, Half second) =>
        first == second;    // Noncompliant {{Do not check floating point equality with exact values, use a range instead.}}
    //        ^^

    bool NFloatEqual(NFloat first, NFloat second) =>
        first == second; // Noncompliant

    bool IsEpsilon<T>(T value) where T : IFloatingPointIeee754<T> =>
        value == T.Epsilon; // Noncompliant

    bool IsPi<T>(T value) where T : IFloatingPointIeee754<T> =>
        value <= T.Pi && ((value >= T.Pi)); // Noncompliant

    bool IsNotE<T>(T value) where T : IFloatingPointIeee754<T> =>
        value > T.E || ((value < T.E)); // Noncompliant

    bool AreEqual<T>(T first, T second) where T : IFloatingPointIeee754<T> =>
        first == second; // Noncompliant

    bool Equal<T>(T first, T second) where T : IBinaryFloatingPointIeee754<T> =>
        first == second; // Noncompliant

    bool TransitiveConstraint<T, U>(T first, T second) where T : U where U : IFloatingPointIeee754<U> =>
        first == second; // Noncompliant

    bool TransitiveConstraintOnSelf<T, U>(T first, T second) where T : U where U : IFloatingPointIeee754<T> =>
        first == second; // Noncompliant

    bool TransitiveNonFloatingConstraint<T, U>(T first, T second) where T : U where U : INumber<T> =>
        first == second; // Compliant

    bool TransitiveConstraintChain<T, U, V>(T first, T second) where T : U where U : V where V : IFloatingPointIeee754<T> =>
        first == second; // Noncompliant

    bool TransitiveNonFloatingConstraintChain<T, U, V>(T first, T second) where T : U where U : V where V : INumber<T> =>
        first == second; // Compliant

    bool TransitiveConstraintIndirectEquality<T, U>(T first, T second) where T : U where U : IFloatingPointIeee754<U> =>
        first <= second && first >= second; // Noncompliant

    bool TransitiveNonFloatingIndirectEquality<T, U>(T first, T second) where T : U where U : INumber<U> =>
        first <= second && first >= second; // Compliant

    bool TransitiveConstraintIndirectInequality<T, U>(T first, T second) where T : U where U : IFloatingPointIeee754<U> =>
        first > second || first < second; // Noncompliant

    bool TransitiveNonFloatingIndirectInequality<T, U>(T first, T second) where T : U where U : INumber<U> =>
        first > second || first < second; // Compliant

    bool TransitiveConstraintNaN<T, U>(T value) where T : U where U : IFloatingPointIeee754<T> =>
        value == T.NaN; // Noncompliant {{Do not check floating point equality with exact values, use 'T.IsNaN()' instead.}}

    // https://sonarsource.atlassian.net/browse/NET-3819
    bool HalfEqualsMethod(Half first, Half second) =>
        first.Equals(second);   // Noncompliant {{Do not check floating point equality with exact values, use a range instead.}}

    bool NFloatEqualsMethod(NFloat first, NFloat second) =>
        first.Equals(second);   // Noncompliant

    // https://sonarsource.atlassian.net/browse/NET-4205
    bool HalfEqualsNaN(Half h) =>
        h.Equals(Half.NaN);     // Compliant NaN check via Equals correctly detects NaN, unlike ==

    bool NFloatEqualsNaN(NFloat nf) =>
        nf.Equals(NFloat.NaN);  // Compliant NaN check via Equals correctly detects NaN, unlike ==

    // Generic .Equals resolves to IEquatable<T>.Equals, whose containing type is the interface (not a floating point type), so it is not detected.
    bool GenericEqualsMethod<T>(T first, T second) where T : IFloatingPointIeee754<T> =>
        first.Equals(second);   // Compliant (FN, generic .Equals is out of scope)
}

public class ReportSpecificMessage_NaN
{
    void HalfNaN(Half h)
    {
        _ = h == Half.NaN; // Noncompliant {{Do not check floating point equality with exact values, use 'Half.IsNaN()' instead.}}
        //    ^^
        h = Half.NaN;      // Compliant, not a comparison
    }

    void NFloatNaN(NFloat nf)
    {
        _ = nf == System.Runtime.InteropServices.NFloat.NaN; // Noncompliant {{Do not check floating point equality with exact values, use 'NFloat.IsNaN()' instead.}}
        _ = nf == NFloat.NaN;                                // Noncompliant {{Do not check floating point equality with exact values, use 'NFloat.IsNaN()' instead.}}
    }

    public void M<T>(T t) where T : IFloatingPointIeee754<T>
    {
        if (t == T.NaN) { } // Noncompliant {{Do not check floating point equality with exact values, use 'T.IsNaN()' instead.}}
        if (T.IsNaN(t)) { } // Compliant
    }
}

public class ReportSpecificMessage_Infinities
{
    void HalfInfinities(Half h)
    {
        _ = h == Half.PositiveInfinity; // Noncompliant {{Do not check floating point equality with exact values, use 'Half.IsPositiveInfinity()' instead.}}
        _ = Half.NegativeInfinity == h; // Noncompliant {{Do not check floating point equality with exact values, use 'Half.IsNegativeInfinity()' instead.}}
    }

    void NFloatInfinities(NFloat nf)
    {
        _ = nf == NFloat.PositiveInfinity; // Noncompliant {{Do not check floating point equality with exact values, use 'NFloat.IsPositiveInfinity()' instead.}}
        _ = NFloat.NegativeInfinity == nf; // Noncompliant {{Do not check floating point equality with exact values, use 'NFloat.IsNegativeInfinity()' instead.}}
    }
}

namespace TestWithUsingStatic
{
    using static System.Runtime.InteropServices.NFloat;

    public class ReportSpecificMessage
    {
        public void WithUsingStatic(double d)
        {
            _ = d == NaN;          // Noncompliant {{Do not check floating point equality with exact values, use 'IsNaN()' instead.}}
            _ = NaN == d;          // Noncompliant {{Do not check floating point equality with exact values, use 'IsNaN()' instead.}}
            _ = NaN == NaN;        // Noncompliant {{Do not check floating point equality with exact values, use 'IsNaN()' instead.}}
            _ = NaN == float.NaN;  // Noncompliant {{Do not check floating point equality with exact values, use 'NFloat.IsNaN()' instead.}}
            _ = double.NaN == NaN; // Noncompliant {{Do not check floating point equality with exact values, use 'double.IsNaN()' instead.}}
        }
    }
}

namespace CSharp15
{
    public class BFloat16Equality
    {
        bool Equal(BFloat16 first, BFloat16 second) =>
            first == second; // Noncompliant - NET-4903

        bool NotEqual(BFloat16 first, BFloat16 second) =>
            first != second; // Noncompliant - NET-4903

        bool EqualsMethod(BFloat16 first, BFloat16 second) =>
            first.Equals(second); // Noncompliant - NET-4903
    }

    public class BFloat16Messages
    {
        void NaN(BFloat16 b)
        {
            _ = b == BFloat16.NaN;                  // Noncompliant {{Do not check floating point equality with exact values, use 'BFloat16.IsNaN()' instead.}}
        }

        void Infinities(BFloat16 b)
        {
            _ = b == BFloat16.PositiveInfinity;     // Noncompliant {{Do not check floating point equality with exact values, use 'BFloat16.IsPositiveInfinity()' instead.}}
            _ = BFloat16.NegativeInfinity == b;     // Noncompliant {{Do not check floating point equality with exact values, use 'BFloat16.IsNegativeInfinity()' instead.}}
        }

        bool EqualsNaN(BFloat16 b) =>
            b.Equals(BFloat16.NaN);                 // Compliant NaN check via Equals correctly detects NaN, unlike ==
    }

    public class DecimalIsNotBinary
    {
        bool Equal(Decimal32 first, Decimal32 second) =>
            first == second;                        // Compliant, decimal floating point types are base-10 and excluded
    }
}
