/*
 * SonarAnalyzer for .NET
 * Copyright (C) SonarSource Sàrl
 * mailto:info AT sonarsource DOT com
 *
 * You can redistribute and/or modify this program under the terms of
 * the Sonar Source-Available License Version 1, as published by SonarSource Sàrl.
 *
 * This program is distributed in the hope that it will be useful,
 * but WITHOUT ANY WARRANTY; without even the implied warranty of
 * MERCHANTABILITY or FITNESS FOR A PARTICULAR PURPOSE.
 * See the Sonar Source-Available License for more details.
 *
 * You should have received a copy of the Sonar Source-Available License
 * along with this program; if not, see https://sonarsource.com/license/ssal/
 */

namespace SonarAnalyzer.Core.Semantics.Extensions;

public static class ITypeSymbolExtensions
{
    extension(ITypeSymbol symbol)
    {
        public bool IsInterface => symbol is { TypeKind: TypeKind.Interface };

        public bool IsClass => symbol is { TypeKind: TypeKind.Class };

        public bool IsStruct => symbol is { TypeKind: TypeKind.Struct } or ITypeParameterSymbol { IsValueType: true };

        public bool IsClassOrStruct => symbol is { IsStruct: true } or { IsClass: true };

        public bool IsExtensionBlock => symbol is { TypeKind: TypeKindEx.Extension };

        public bool IsNullableValueType => symbol is { IsStruct: true } and ({ SpecialType: SpecialType.System_Nullable_T } or { OriginalDefinition.SpecialType: SpecialType.System_Nullable_T });

        public bool IsNonNullableValueType => symbol is { IsStruct: true, IsNullableValueType: false };

        public bool IsNullableOfUnion => symbol.NullableUnderlyingType() is { IsUnion: true };

        // "T : Enum" is assumed to be a concrete enum, although System.Enum itself is a reference type. "struct, Enum" is exact.
        public bool IsEnum => symbol is { TypeKind: TypeKind.Enum } || (symbol is ITypeParameterSymbol typeParameter && IsEnumConstrained(typeParameter));

        public bool CanBeNull => symbol is { IsReferenceType: true } or { IsNullableValueType: true };

        // For a union, the null default value is a null payload: the union struct itself is never null.
        // Only a union whose Value and HasValue are compiler-synthesized is known to have a null payload by default.
        // A hand-written union or one with a custom member provider can compute them arbitrarily.
        public bool HasNullDefaultValue =>
            symbol.IsReferenceType
            || (symbol.IsUnion
                && !symbol.HasCustomUnionMemberProvider
                && symbol.GetMembers().All(x => x.Name is not ("Value" or "HasValue") || x.IsImplicitlyDeclared));

        // The compiler accepts only an IUnionMembers nested in the union, but also when it is implemented through a base interface.
        public bool HasCustomUnionMemberProvider => symbol.AllInterfaces.Any(x => x.Name == "IUnionMembers" && symbol.Equals(x.ContainingType));

        public bool IsNullableBoolean => symbol.IsNullableOf(KnownType.System_Boolean);

        /// <summary>
        /// <see langword="true"/> if the type can act as the awaiter of an <see langword="await"/> expression.
        /// </summary>
        /// <remarks>
        /// A usable awaiter also needs <c>IsCompleted</c> and <c>GetResult()</c>, but we avoid the member scan of this and all base types for performance reasons.
        /// </remarks>
        public bool CanBeAwaiter => symbol.Implements(KnownType.System_Runtime_CompilerServices_INotifyCompletion);

        public IEnumerable<INamedTypeSymbol> SelfAndBaseTypes
        {
            get
            {
                if (symbol is null)
                {
                    yield break;
                }

                var currentType = symbol;
                while (currentType?.Kind == SymbolKind.NamedType)
                {
                    yield return (INamedTypeSymbol)currentType;
                    currentType = currentType.BaseType;
                }
            }
        }

        /// <summary>
        /// The type itself, plus, for a type parameter, all types it is constrained to (transitively).
        /// Depth-first, in declaration order, without duplicates.
        /// Needed because Roslyn exposes neither <c>BaseType</c> nor <c>AllInterfaces</c> for type parameters.
        /// </summary>
        public IEnumerable<ITypeSymbol> SelfAndTransitiveConstraintTypes
        {
            get
            {
                if (symbol is null)
                {
                    yield break;
                }

                if (symbol is not ITypeParameterSymbol)
                {
                    yield return symbol;
                    yield break;
                }

                var visited = new HashSet<ITypeSymbol>();
                var pending = new Stack<ITypeSymbol>();
                pending.Push(symbol);
                while (pending.Count > 0)
                {
                    var current = pending.Pop();
                    if (!visited.Add(current))
                    {
                        continue;
                    }

                    yield return current;
                    if (current is ITypeParameterSymbol typeParameter)
                    {
                        foreach (var constraintType in typeParameter.ConstraintTypes.Reverse())  // Reverse to visit them in declaration order
                        {
                            pending.Push(constraintType);
                        }
                    }
                }
            }
        }

        public bool Is(TypeKind typeKind) =>
            symbol?.TypeKind == typeKind;

        public bool Is(KnownType type) =>
            symbol is not null && type.Matches(symbol);

        public bool IsAny(params KnownType[] types)
        {
            if (symbol is null)
            {
                return false;
            }

            // For is twice as fast as foreach on ImmutableArray so don't use Linq here
            for (var i = 0; i < types.Length; i++)
            {
                if (types[i].Matches(symbol))
                {
                    return true;
                }
            }

            return false;
        }

        public bool IsAny(ImmutableArray<KnownType> types)
        {
            if (symbol is null)
            {
                return false;
            }

            // For is twice as fast as foreach on ImmutableArray so don't use Linq here
            for (var i = 0; i < types.Length; i++)
            {
                if (types[i].Matches(symbol))
                {
                    return true;
                }
            }

            return false;
        }

        public bool IsNullableOfAny(ImmutableArray<KnownType> argumentTypes) =>
            NullableTypeArgument(symbol).IsAny(argumentTypes);

        public bool IsNullableOf(KnownType typeArgument) =>
            NullableTypeArgument(symbol).Is(typeArgument);

        public bool Implements(KnownType type) =>
            symbol is not null
            && symbol.AllInterfaces.Any(x => x.ConstructedFrom.Is(type));

        public bool ImplementsAny(ImmutableArray<KnownType> types) =>
            symbol is not null
            && symbol.AllInterfaces.Any(x => x.ConstructedFrom.IsAny(types));

        public bool ImplementsAny(params KnownType[] types) =>
            symbol is not null
            && symbol.AllInterfaces.Any(x => x.ConstructedFrom.IsAny(types));

        public bool DerivesFrom(KnownType type)
        {
            var currentType = symbol;
            while (currentType is not null)
            {
                if (currentType.Is(type))
                {
                    return true;
                }
                currentType = currentType.BaseType?.ConstructedFrom;
            }

            return false;
        }

        public bool DerivesFrom(ITypeSymbol type)
        {
            var currentType = symbol;
            while (currentType is not null)
            {
                if (currentType.Equals(type) || (currentType is INamedTypeSymbol { ConstructedFrom: { } constructedFrom } && constructedFrom.Equals(type)))
                {
                    return true;
                }
                currentType = currentType.BaseType?.ConstructedFrom;
            }

            return false;
        }

        public bool DerivesFromAny(ImmutableArray<KnownType> baseTypes)
        {
            var currentType = symbol;
            while (currentType is not null)
            {
                if (currentType.IsAny(baseTypes))
                {
                    return true;
                }
                currentType = currentType.BaseType?.ConstructedFrom;
            }

            return false;
        }

        /// <summary>
        /// Returns the underlying value type <c>T</c> of <see cref="Nullable{T}"/>, or <see langword="null"/> if
        /// <paramref name="symbol"/> is not a nullable value type. Does not affect nullable reference types (NRT annotations).
        /// </summary>
        public ITypeSymbol NullableUnderlyingType() =>
            symbol is INamedTypeSymbol { OriginalDefinition.SpecialType: SpecialType.System_Nullable_T, TypeArguments.Length: 1 } nullable
                ? nullable.TypeArguments[0]
                : null;

        /// <summary>
        /// Returns the underlying value type <c>T</c> of <see cref="Nullable{T}"/>, or <paramref name="symbol"/> unchanged
        /// if it is not a nullable value type. Does not affect nullable reference types (NRT annotations).
        /// </summary>
        public ITypeSymbol NullableUnderlyingTypeOrSelf() =>
            symbol.NullableUnderlyingType() ?? symbol;

        public bool DerivesOrImplements(KnownType baseType) =>
            symbol.Implements(baseType) || symbol.DerivesFrom(baseType);

        public bool DerivesOrImplements(ITypeSymbol baseType) =>
            symbol.Implements(baseType) || symbol.DerivesFrom(baseType);

        public bool DerivesOrImplementsAny(ImmutableArray<KnownType> baseTypes) =>
            symbol.ImplementsAny(baseTypes) || symbol.DerivesFromAny(baseTypes);

        /// <summary>
        /// True if the predicate holds for the type or any type nested in it: array elements, pointed-at types,
        /// type arguments (tuple elements included), containing types and function pointer signatures.
        /// Does not look into type parameter constraints, base types or interfaces.
        /// </summary>
        public bool AnyStructuralType(Func<ITypeSymbol, bool> predicate) =>
            symbol is not null
            && (predicate(symbol)
                || symbol switch
                {
                    IArrayTypeSymbol array => array.ElementType.AnyStructuralType(predicate),
                    IPointerTypeSymbol pointer => pointer.PointedAtType.AnyStructuralType(predicate),
                    INamedTypeSymbol named => StructuralTypeArguments(named).Any(x => x.AnyStructuralType(predicate)) || named.ContainingType.AnyStructuralType(predicate),
                    { TypeKind: TypeKindEx.FunctionPointer } => FunctionPointerTypes(symbol).Any(x => x.AnyStructuralType(predicate)),
                    _ => false,
                });

        /// <summary>
        /// True if the type parameter appears anywhere in the type, see <see cref="AnyStructuralType"/>.
        /// Compared with <c>Equals</c>, so a constructed member's type parameter differs from the one on its <c>OriginalDefinition</c>.
        /// </summary>
        public bool ContainsTypeParameter(ITypeParameterSymbol typeParameter) =>
            symbol.AnyStructuralType(x => x.Equals(typeParameter));

        /// <summary>
        /// True if both types have the same structure. Type parameters are compared with <paramref name="typeParametersMatch"/>
        /// (see <see cref="TypeParameterEquivalence"/>); everything else by symbol equality or recursively. Function pointers also need the same ref kinds.
        /// Ignores tuple element names, nullable annotations and function pointer calling conventions.
        /// Error types only match themselves.
        /// </summary>
        public bool IsStructurallyEquivalentTo(ITypeSymbol other, TypeParameterEquivalence.Match typeParametersMatch) =>
            symbol is null || other is null
                ? symbol is null && other is null
                : symbol.Equals(other)
                    || symbol switch
                    {
                        ITypeParameterSymbol x => other is ITypeParameterSymbol y && typeParametersMatch(x, y),
                        IArrayTypeSymbol x => other is IArrayTypeSymbol y && x.Rank == y.Rank && x.ElementType.IsStructurallyEquivalentTo(y.ElementType, typeParametersMatch),
                        IPointerTypeSymbol x => other is IPointerTypeSymbol y && x.PointedAtType.IsStructurallyEquivalentTo(y.PointedAtType, typeParametersMatch),
                        INamedTypeSymbol { TypeKind: not TypeKind.Error } x => other is INamedTypeSymbol y && AreStructurallyEquivalent(x, y, typeParametersMatch),
                        { TypeKind: TypeKindEx.FunctionPointer } x => other.TypeKind == TypeKindEx.FunctionPointer && AreFunctionPointersEquivalent(x, other, typeParametersMatch),
                        _ => false,
                    };

        private bool Implements(ISymbol type) =>
            symbol is not null
            && symbol.AllInterfaces.Any(x => type.IsDefinition ? x.OriginalDefinition.Equals(type) : x.Equals(type));
    }

    extension(ISymbol symbol)
    {
        public ITypeSymbol SymbolType =>
            symbol switch
            {
                ILocalSymbol x => x.Type,
                IFieldSymbol x => x.Type,
                IPropertySymbol x => x.Type,
                IParameterSymbol x => x.Type,
                IAliasSymbol x => x.Target as ITypeSymbol,
                IMethodSymbol { MethodKind: MethodKind.Constructor } x => x.ContainingType,
                IMethodSymbol x => x.ReturnType,
                ITypeSymbol x => x,
                _ => null,
            };
    }

    // Hot path: called for every field reference by symbolic execution. Cheap exits first, then a single walk.
    // A "class" constraint reached through another type parameter makes this a reference type, which Roslyn does not propagate.
    private static bool IsEnumConstrained(ITypeParameterSymbol typeParameter)
    {
        if (typeParameter.HasReferenceTypeConstraint || typeParameter.ConstraintTypes.IsEmpty)
        {
            return false;
        }
        var hasEnumConstraint = false;
        foreach (var constraintType in typeParameter.SelfAndTransitiveConstraintTypes)
        {
            if (constraintType is ITypeParameterSymbol { HasReferenceTypeConstraint: true })
            {
                return false;
            }
            hasEnumConstraint |= constraintType.SpecialType == SpecialType.System_Enum;
        }
        return hasEnumConstraint;
    }

    // Parameter types in order, then the return type, like the type arguments of the function pointer.
    private static IEnumerable<ITypeSymbol> FunctionPointerTypes(ITypeSymbol functionPointer)
    {
        var signature = IFunctionPointerTypeSymbolWrapper.From(functionPointer).Signature;
        return signature.Parameters.Select(x => x.Type).Append(signature.ReturnType);
    }

    private static bool AreFunctionPointersEquivalent(ITypeSymbol first, ITypeSymbol second, TypeParameterEquivalence.Match typeParametersMatch)
    {
        var firstSignature = IFunctionPointerTypeSymbolWrapper.From(first).Signature;
        var secondSignature = IFunctionPointerTypeSymbolWrapper.From(second).Signature;
        return firstSignature.Parameters.Length == secondSignature.Parameters.Length
            && firstSignature.RefKind == secondSignature.RefKind
            && firstSignature.ReturnType.IsStructurallyEquivalentTo(secondSignature.ReturnType, typeParametersMatch)
            && firstSignature.Parameters.Zip(secondSignature.Parameters, (a, b) => a.RefKind == b.RefKind && a.Type.IsStructurallyEquivalentTo(b.Type, typeParametersMatch)).All(x => x);
    }

    // Tuples are their own OriginalDefinition in VB and expose their element types instead of type arguments there.
    private static ImmutableArray<ITypeSymbol> StructuralTypeArguments(INamedTypeSymbol named) =>
        named.IsTupleType
            ? named.TupleElements.Select(x => x.Type).ToImmutableArray()
            : named.TypeArguments;

    private static bool AreStructurallyEquivalent(INamedTypeSymbol first, INamedTypeSymbol second, TypeParameterEquivalence.Match typeParametersMatch)
    {
        if (first.IsTupleType != second.IsTupleType || (!first.IsTupleType && !first.OriginalDefinition.Equals(second.OriginalDefinition)))
        {
            return false;
        }

        var firstArguments = StructuralTypeArguments(first);
        var secondArguments = StructuralTypeArguments(second);
        return firstArguments.Length == secondArguments.Length
            && firstArguments.Zip(secondArguments, (a, b) => a.IsStructurallyEquivalentTo(b, typeParametersMatch)).All(x => x)
            && first.ContainingType.IsStructurallyEquivalentTo(second.ContainingType, typeParametersMatch);
    }

    private static ITypeSymbol NullableTypeArgument(ITypeSymbol type) =>
        type is INamedTypeSymbol namedType && namedType.OriginalDefinition.Is(KnownType.System_Nullable_T)
            ? namedType.TypeArguments[0]
            : null;
}
