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

/// <summary>
/// Policies for <see cref="ITypeSymbolExtensions.IsStructurallyEquivalentTo"/> that decide when two type parameters count as the same.
/// </summary>
public static class TypeParameterEquivalence
{
    /// <summary>
    /// Same symbol, or two method type parameters at the same position.
    /// For comparing signatures of methods with the same number of type parameters (overrides, hiding, overloads).
    /// Don't use it when a signature mentions type parameters of several methods (for example a local function): positions restart at 0 in each method.
    /// </summary>
    public static readonly Match ByMethodOrdinal = static (x, y) =>
        x.Equals(y)
        || (x.TypeParameterKind == TypeParameterKind.Method && y.TypeParameterKind == TypeParameterKind.Method && x.Ordinal == y.Ordinal);

    /// <summary>
    /// Same name, whoever declares the type parameter.
    /// For syntactically identical code. A type parameter that hides another of the same name (CS0693) matches the hidden one.
    /// </summary>
    public static readonly Match ByName = static (x, y) => x.Name == y.Name;

    /// <summary>
    /// Decides whether two type parameters count as the same.
    /// </summary>
    public delegate bool Match(ITypeParameterSymbol first, ITypeParameterSymbol second);
}
