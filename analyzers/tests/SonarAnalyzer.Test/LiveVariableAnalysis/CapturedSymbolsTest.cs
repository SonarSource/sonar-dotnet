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

using SonarAnalyzer.CFG.Extensions;
using SonarAnalyzer.CFG.LiveVariableAnalysis;
using SonarAnalyzer.CFG.Roslyn;
using SonarAnalyzer.ShimLayer;
using IParameterReferenceOperation = Microsoft.CodeAnalysis.Operations.IParameterReferenceOperation;

namespace SonarAnalyzer.Test.LiveVariableAnalysis;

[TestClass]
public class CapturedSymbolsTest
{
    private static readonly Context Ctx = new();

    [TestMethod]
    public void All_Count_ReflectsAll() =>
        CapturedSymbols.Create(new HashSet<ISymbol>(Ctx.AllSymbols, SymbolEqualityComparer.Default)).All.Count.Should().Be(Ctx.AllSymbols.Length);

    [TestMethod]
    public void All_ReflectsAllSymbols() =>
        CapturedSymbols.Create(new HashSet<ISymbol>(Ctx.AllSymbols, SymbolEqualityComparer.Default)).All.Should().BeEquivalentTo(Ctx.AllSymbols);

    [TestMethod]
    public void Contains_DelegatesToAll()
    {
        var sut = CapturedSymbols.Create([Ctx.AllSymbols[0]]);
        sut.Contains(Ctx.AllSymbols[0]).Should().BeTrue();
        sut.Contains(Ctx.AllSymbols[1]).Should().BeFalse();
    }

    [TestMethod]
    public void Create_NullOrEmpty_ReturnsEmptySingleton()
    {
        CapturedSymbols.Create(null).Should().BeSameAs(CapturedSymbols.Empty);
        CapturedSymbols.Create([]).Should().BeSameAs(CapturedSymbols.Empty);
    }

    [TestMethod]
    public void By_UnknownLambda_ReturnsEmpty() =>
        CapturedSymbols.Create(new HashSet<ISymbol>(Ctx.AllSymbols, SymbolEqualityComparer.Default)).By(Ctx.LambdaA).Should().BeEmpty();

    [TestMethod]
    public void By_KnownLambda_ReturnsOnlyItsOwnSymbols()
    {
        var byLambda = new LambdaCaptures
        {
            { Ctx.LambdaA, [Ctx.AllSymbols[0]] },
            { Ctx.LambdaB, [Ctx.AllSymbols[1]] }
        };
        var sut = CapturedSymbols.Create(new HashSet<ISymbol>(byLambda.Values.SelectMany(x => x), SymbolEqualityComparer.Default), byLambda);
        sut.By(Ctx.LambdaA).Should().BeEquivalentTo([Ctx.AllSymbols[0]]);
        sut.By(Ctx.LambdaB).Should().BeEquivalentTo([Ctx.AllSymbols[1]]);
    }

    private sealed class Context
    {
        public ISymbol[] AllSymbols { get; }
        public IFlowAnonymousFunctionOperationWrapper LambdaA { get; }
        public IFlowAnonymousFunctionOperationWrapper LambdaB { get; }

        public Context()
        {
            var cfg = TestCompiler.CompileCfgBodyCS(
                """
                System.Func<int> a = () => first;
                System.Func<int> b = () => second;
                """,
                "int first, int second");
            AllSymbols = cfg.OriginalOperation.DescendantsAndSelf()
                .OfType<IParameterReferenceOperation>()
                .Select(x => x.Parameter)
                .Distinct<ISymbol>(SymbolEqualityComparer.Default)
                .ToArray();
            LambdaA = FlowAnonymousFunctionOperation(cfg, "() => first");
            LambdaB = FlowAnonymousFunctionOperation(cfg, "() => second");
        }

        private static IFlowAnonymousFunctionOperationWrapper FlowAnonymousFunctionOperation(ControlFlowGraph cfg, string withSyntax) =>
            cfg.FlowAnonymousFunctionOperations().Single(x => x.WrappedInstance.Syntax.ToString() == withSyntax);
    }
}
