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

namespace SonarAnalyzer.CFG.LiveVariableAnalysis;

public sealed class CapturedSymbols
{
    public static readonly CapturedSymbols Empty = new([], []);

    private static readonly LambdaCaptures NoLambdaCaptures = [];

    private readonly HashSet<ISymbol> all;
    private readonly LambdaCaptures byLambda;

    public IReadOnlyCollection<ISymbol> All => all;

    private CapturedSymbols(HashSet<ISymbol> all, LambdaCaptures byLambda)
    {
        this.all = all;
        this.byLambda = byLambda;
    }

    // All and byLambda are the already-correct pieces the caller has on hand after Analyze(): no recomputation, no allocation beyond this instance for the non-empty case.
    public static CapturedSymbols Create(HashSet<ISymbol> all, LambdaCaptures byLambda = null) =>
        all is { Count: > 0 } ? new(all, byLambda ?? NoLambdaCaptures) : Empty;

    public IReadOnlyCollection<ISymbol> By(IFlowAnonymousFunctionOperationWrapper lambda) =>
        byLambda.TryGetValue(lambda, out var symbols) ? symbols : [];

    public bool Contains(ISymbol symbol) =>
        all.Contains(symbol);
}

public sealed class LambdaCaptures : Dictionary<IFlowAnonymousFunctionOperationWrapper, HashSet<ISymbol>>
{
}
