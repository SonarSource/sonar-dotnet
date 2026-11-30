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

using SonarAnalyzer.CFG.Roslyn;
using SonarAnalyzer.CFG.Syntax.Utilities;

namespace SonarAnalyzer.CFG.LiveVariableAnalysis;

public sealed class RoslynLiveVariableAnalysis : LiveVariableAnalysisBase<ControlFlowGraph, BasicBlockWrapper>
{
    private readonly Dictionary<CaptureIdWrapper, List<ISymbol>> flowCaptures = [];
    private readonly Dictionary<int, List<BasicBlockWrapper>> blockPredecessors = [];
    private readonly Dictionary<int, List<BasicBlockWrapper>> blockSuccessors = [];
    private readonly SyntaxClassifierBase syntaxClassifier;
    private LambdaCaptures capturedByLambda;

    internal ImmutableDictionary<int, List<BasicBlockWrapper>> BlockPredecessors => blockPredecessors.ToImmutableDictionary();

    protected override BasicBlockWrapper ExitBlock => Cfg.ExitBlock;

    public RoslynLiveVariableAnalysis(ControlFlowGraph cfg, SyntaxClassifierBase syntaxClassifier, CancellationToken cancel)
        : base(cfg, OriginalDeclaration(cfg.OriginalOperation), cancel)
    {
        this.syntaxClassifier = syntaxClassifier;
        foreach (var ordinal in cfg.Blocks.Select(x => x.Ordinal))
        {
            blockPredecessors.Add(ordinal, []);
            blockSuccessors.Add(ordinal, []);
        }
        foreach (var block in cfg.Blocks)
        {
            BuildBranches(block);
        }
        ResolveCaptures(cfg);
        Analyze();
    }

    public IEnumerable<ISymbol> ParameterOrLocalSymbols(IOperation operation)
    {
        var candidates = operation switch
        {
            { AsParameterReference.Parameter: { } parameter } => [parameter],
            { AsLocalReference.Local: { } local } => [local],
            { AsFlowCaptureReference.Id: { } id } when flowCaptures.TryGetValue(id, out var symbols) => symbols,
            _ => []
        };
        return candidates.Where(IsLocal);
    }

    public override bool IsLocal(ISymbol symbol) =>
        originalDeclaration.Equals(symbol?.ContainingSymbol);

    protected override CapturedSymbols BuildCapturedVariables(HashSet<ISymbol> captured) =>
        CapturedSymbols.Create(captured, capturedByLambda);

    protected override IEnumerable<BasicBlockWrapper> ReversedBlocks() =>
        Cfg.Blocks.Reverse();

    protected override IEnumerable<BasicBlockWrapper> Predecessors(BasicBlockWrapper block) =>
        blockPredecessors[block.Ordinal];

    protected override IEnumerable<BasicBlockWrapper> Successors(BasicBlockWrapper block) =>
        blockSuccessors[block.Ordinal];

    protected override State ProcessBlock(BasicBlockWrapper block)
    {
        var ret = new RoslynState(this);
        ret.ProcessBlock(Cfg, block);
        return ret;
    }

    private void ResolveCaptures(ControlFlowGraph cfg) =>
        ResolveCaptures(cfg, []);

    private void ResolveCaptures(ControlFlowGraph cfg, HashSet<ISymbol> processedLocalFunctions)
    {
        foreach (var operation in cfg.Blocks.SelectMany(x => x.OperationsAndBranchValue).ToExecutionOrder())
        {
            if (operation.AsFlowCapture is { } flowCapture)
            {
                ProcessFlowCapture(flowCapture);
            }
            else if (operation.AsFlowAnonymousFunction is { Symbol.IsStatic: false } flowAnonymousFunction)
            {
                ResolveCaptures(cfg.GetAnonymousFunctionControlFlowGraph(flowAnonymousFunction, Cancel), processedLocalFunctions);
            }
            else if (operation.AsInvocation is { } invocation && HandleLocalFunction(processedLocalFunctions, invocation.TargetMethod.ConstructedFrom) is { } invocationLocalFunction)
            {
                ResolveCaptures(cfg.FindLocalFunctionCfgInScope(invocationLocalFunction, Cancel), processedLocalFunctions);
            }
            else if (operation.AsMethodReference is { } reference && HandleLocalFunction(processedLocalFunctions, reference.Method.ConstructedFrom) is { } referenceLocalFunction)
            {
                ResolveCaptures(cfg.FindLocalFunctionCfgInScope(referenceLocalFunction, Cancel), processedLocalFunctions);
            }
        }
    }

    private void ProcessFlowCapture(IFlowCaptureOperationWrapper flowCapture)
    {
        if (flowCapture.Value.AsFlowCaptureReference is { } captureReference
            && flowCaptures.TryGetValue(captureReference.Id, out var symbols))
        {
            AppendFlowCaptureReference(flowCapture.Id, symbols);
        }
        else
        {
            AppendFlowCaptureReference(flowCapture.Id, ParameterOrLocalSymbols(flowCapture.Value));
        }
    }

    // We need ConstructedFrom because TargetMethod of a generic local function invocation is not the correct symbol (has IsDefinition=False and wrong ContainingSymbol)
    private static IMethodSymbol HandleLocalFunction(HashSet<ISymbol> processed, IMethodSymbol method) =>
        method.ConstructedFrom is { MethodKind: MethodKindEx.LocalFunction, IsStatic: false } localFunction && processed.Add(localFunction)
            ? localFunction
            : null;

    private void AppendFlowCaptureReference(CaptureIdWrapper id, IEnumerable<ISymbol> symbols)
    {
        if (!flowCaptures.TryGetValue(id, out var list))
        {
            list = [];
            flowCaptures.Add(id, list);
        }
        list.AddRange(symbols);
    }

    private void BuildBranches(BasicBlockWrapper block)
    {
        foreach (var successor in block.Successors)
        {
            if (successor.Destination.WrappedInstance is not null)
            {
                // When exiting finally region, redirect to finally instead of the normal destination
                AddBranch(successor.Source, successor.FinallyRegions.Any() ? Cfg.Blocks[successor.FinallyRegions.First().FirstBlockOrdinal] : successor.Destination);
            }
            else if (successor.Source.EnclosingRegion is { Kind: ControlFlowRegionKind.Finally } finallyRegion)
            {
                BuildBranchesFinally(successor.Source, finallyRegion);
            }
            foreach (var catchOrFilterRegion in successor.EnteringRegions.Where(x => x.Kind == ControlFlowRegionKind.TryAndCatch).SelectMany(CatchOrFilterRegions))
            {
                AddBranch(block, Cfg.Blocks[catchOrFilterRegion.FirstBlockOrdinal]);
            }
        }
        if (block.EnclosingNonLocalLifetimeRegion is { Kind: ControlFlowRegionKind.Try } tryRegion)
        {
            var catchesAll = false;
            if (tryRegion.EnclosingRegion(ControlFlowRegionKind.TryAndCatch) is { } tryAndCatchRegion)
            {
                foreach (var catchOrFilterRegion in CatchOrFilterRegions(tryAndCatchRegion))
                {
                    AddBranch(block, Cfg.Blocks[catchOrFilterRegion.FirstBlockOrdinal]);
                    catchesAll = catchesAll || (catchOrFilterRegion.Kind == ControlFlowRegionKind.Catch && IsCatchAllType(catchOrFilterRegion.ExceptionType));
                }
            }
            if (!catchesAll && block.EnclosingRegion(ControlFlowRegionKind.TryAndFinally)?.NestedRegion(ControlFlowRegionKind.Finally) is { WrappedInstance: not null } finallyRegion)
            {
                var finallyBlock = Cfg.Blocks[finallyRegion.FirstBlockOrdinal];
                AddBranch(block, finallyBlock);
                AddPredecessorsOutsideRegion(finallyBlock);
            }
        }
        if (block.IsEnclosedIn(ControlFlowRegionKind.Catch) || block.IsEnclosedIn(ControlFlowRegionKind.Filter))
        {
            BuildBranchesCatch(block);
        }
        if (block.EnclosingNonLocalLifetimeRegion is { Kind: ControlFlowRegionKind.Finally } nonLocalFinally)
        {
            BuildBranchesToOuterCatch(block, nonLocalFinally.EnclosingRegion);
        }

        void AddPredecessorsOutsideRegion(BasicBlockWrapper destination)
        {
            // We assume that current block can throw in its first operation. Therefore predecessors outside this tryRegion need to be redirected to catch/filter/finally
            foreach (var predecessor in block.Predecessors.Where(x => x.Source.Ordinal < tryRegion.FirstBlockOrdinal || x.Source.Ordinal > tryRegion.LastBlockOrdinal))
            {
                AddBranch(predecessor.Source, destination);
            }
        }
    }

    private void BuildBranchesCatch(BasicBlockWrapper source)
    {
        if (source.Successors.Any(x => x.Semantics is ControlFlowBranchSemantics.Rethrow or ControlFlowBranchSemantics.Throw))
        {
            BuildBranchesRethrow(source);
        }
        else if (source.EnclosingRegion(ControlFlowRegionKind.TryAndCatch) is { } innerTryCatch)
        {
            BuildBranchesToOuterCatch(source, innerTryCatch);
        }
    }

    private void BuildBranchesToOuterCatch(BasicBlockWrapper source, ControlFlowRegionWrapper region)
    {
        if (region.EnclosingRegion(ControlFlowRegionKind.Try) is { } outerTry
            && outerTry.EnclosingRegion(ControlFlowRegionKind.TryAndCatch) is { } outerTryCatch)
        {
            foreach (var outerCatch in CatchOrFilterRegions(outerTryCatch))
            {
                AddBranch(source, Cfg.Blocks[outerCatch.FirstBlockOrdinal]);
            }
        }
    }

    private void BuildBranchesFinally(BasicBlockWrapper source, ControlFlowRegionWrapper finallyRegion)
    {
        foreach (var trySuccessor in TryRegionSuccessors(source.EnclosingRegion))
        {
            // Redirect exit from finally to the next block
            var destination = trySuccessor.FinallyRegions.SkipWhile(x => x != finallyRegion).Skip(1).FirstOrDefault() is { WrappedInstance: not null } nextOuterFinally
                ? Cfg.Blocks[nextOuterFinally.FirstBlockOrdinal]    // Outer finally that directly follows this finally
                : trySuccessor.Destination;                         // Normal block directly after this finally
            AddBranch(source, destination);
        }
    }

    private void BuildBranchesRethrow(BasicBlockWrapper block)
    {
        var currentTryCatchRegion = block.EnclosingRegion(ControlFlowRegionKind.TryAndCatch).Value;
        var reachableHandlerRegions = currentTryCatchRegion.NestedRegion(ControlFlowRegionKind.Try).ReachableHandlers;
        var reachableCatchAndFinallyBlocks = reachableHandlerRegions.Where(x => x.FirstBlockOrdinal > currentTryCatchRegion.LastBlockOrdinal).SelectMany(x => x.Blocks(Cfg));
        // On the use of `EnclosingRegion` below: Other than a finally region, a `Catch` region also acts as a `LocalLifetime` region.
        // Therefore blocks in a `catch` always have the `Catch` region as their direct parent and thus checking `EnclosingRegion` instead of `IsEnclosedIn` is sufficient.
        foreach (var catchBlock in reachableCatchAndFinallyBlocks.Where(x => x.EnclosingRegion.Kind is ControlFlowRegionKind.Catch))
        {
            AddBranch(block, catchBlock);
        }
        if (reachableCatchAndFinallyBlocks.FirstOrDefault(x => x.IsEnclosedIn(ControlFlowRegionKind.Finally)) is { WrappedInstance: not null } finallyBlock)
        {
            AddBranch(block, finallyBlock);
        }
    }

    private void AddBranch(BasicBlockWrapper source, BasicBlockWrapper destination)
    {
        blockSuccessors[source.Ordinal].Add(destination);
        blockPredecessors[destination.Ordinal].Add(source);
    }

    private IEnumerable<ControlFlowBranchWrapper> TryRegionSuccessors(ControlFlowRegionWrapper finallyRegion)
    {
        var tryRegion = finallyRegion.EnclosingRegion.NestedRegion(ControlFlowRegionKind.Try);
        return tryRegion.Blocks(Cfg).SelectMany(x => x.Successors).Where(x => x.FinallyRegions.Contains(finallyRegion));
    }

    private static IEnumerable<ControlFlowRegionWrapper> CatchOrFilterRegions(ControlFlowRegionWrapper tryAndCatchRegion)
    {
        foreach (var region in tryAndCatchRegion.NestedRegions)
        {
            if (region.Kind == ControlFlowRegionKind.Catch)
            {
                yield return region;
            }
            else if (region.Kind == ControlFlowRegionKind.FilterAndHandler)
            {
                yield return region.NestedRegions.Single(x => x.Kind == ControlFlowRegionKind.Filter);
            }
        }
    }

    private static bool IsCatchAllType(ITypeSymbol exceptionType) =>
        exceptionType.SpecialType == SpecialType.System_Object  // catch { ... }
        || exceptionType is { ContainingNamespace: { Name: nameof(System), ContainingNamespace.IsGlobalNamespace: true }, Name: nameof(Exception) };  // catch(Exception) { ... }

    private static ISymbol OriginalDeclaration(IOperation originalOperation)
    {
        if (originalOperation.IsAnyKind(OperationKindEx.MethodBody, OperationKindEx.Block, OperationKindEx.ConstructorBody))
        {
            var syntax = originalOperation.Syntax.IsKind(Microsoft.CodeAnalysis.CSharp.SyntaxKind.ArrowExpressionClause) ? originalOperation.Syntax.Parent : originalOperation.Syntax;
            return originalOperation.SemanticModel.GetDeclaredSymbol(syntax);
        }
        else
        {
            return originalOperation switch
            {
                { AsAnonymousFunction.Symbol: { } symbol } => symbol,
                { AsLocalFunction.Symbol: { } symbol } => symbol,
                _ => throw new NotSupportedException($"Operations of kind: {originalOperation.Kind} are not supported.")
            };
        }
    }

    private sealed class RoslynState : State
    {
        private readonly RoslynLiveVariableAnalysis owner;

        public RoslynState(RoslynLiveVariableAnalysis owner) =>
            this.owner = owner;

        public void ProcessBlock(ControlFlowGraph cfg, BasicBlockWrapper block)
        {
            foreach (var operation in block.OperationsAndBranchValue.ToReversedExecutionOrder())
            {
                ProcessOperation(cfg, operation);
            }
        }

        private void ProcessOperation(ControlFlowGraph cfg, IOperation operation)
        {
            // Everything that is added here needs to be considered inside ProcessCaptured as well
            if (operation.AsLocalReference is { } localReference)
            {
                ProcessParameterOrLocalReference(localReference);
            }
            else if (operation.AsParameterReference is { } parameterReference)
            {
                ProcessParameterOrLocalReference(parameterReference);
            }
            else if (operation.AsFlowCaptureReference is { } flowCaptureReference)
            {
                ProcessParameterOrLocalReference(flowCaptureReference);
            }
            else if (operation.AsSimpleAssignment is { } assignment)
            {
                ProcessSimpleAssignment(assignment);
            }
            else if (operation.AsFlowAnonymousFunction is { } flowAnonymousFunction)
            {
                ProcessFlowAnonymousFunction(cfg, flowAnonymousFunction);
            }
            else if (operation.AsInvocation is { } invocation)
            {
                ProcessLocalFunction(cfg, invocation.TargetMethod);
            }
            else if (operation.AsMethodReference is { } methodReference)
            {
                ProcessLocalFunction(cfg, methodReference.Method);
                // For .Select(variable.MethodReference), there's no LocalReferenceOperation in the CFG for variable, so we handle it from the syntax
                if (owner.syntaxClassifier.MemberAccessExpression(operation.Syntax) is { } expression)
                {
                    var symbol = owner.Cfg.OriginalOperation.SemanticModel.GetSymbolInfo(expression).Symbol;
                    if (symbol is ILocalSymbol or IParameterSymbol && owner.IsLocal(symbol))
                    {
                        ProcessParameterOrLocalSymbols([symbol], symbol is IParameterSymbol { RefKind: RefKind.Out }, false);
                    }
                }
            }
        }

        private void ProcessParameterOrLocalReference(IOperationWrapper reference) =>
            ProcessParameterOrLocalSymbols(
                owner.ParameterOrLocalSymbols(reference.WrappedInstance),
                reference.IsOutArgument,
                reference.IsAssignmentTarget || reference.Parent?.Kind == OperationKindEx.FlowCapture);

        private void ProcessParameterOrLocalSymbols(IEnumerable<ISymbol> symbols, bool isOutArgument, bool isAssignmentTarget)
        {
            if (isOutArgument)
            {
                Assigned.UnionWith(symbols);
                UsedBeforeAssigned.ExceptWith(symbols);
            }
            else if (!isAssignmentTarget)
            {
                UsedBeforeAssigned.UnionWith(symbols);
            }
        }

        private void ProcessSimpleAssignment(ISimpleAssignmentOperationWrapper assignment)
        {
            var targets = owner.ParameterOrLocalSymbols(assignment.Target);
            Assigned.UnionWith(targets);
            UsedBeforeAssigned.ExceptWith(targets);
        }

        private void ProcessFlowAnonymousFunction(ControlFlowGraph cfg, IFlowAnonymousFunctionOperationWrapper anonymousFunction)
        {
            if (!anonymousFunction.Symbol.IsStatic) // Performance: No need to descent into static
            {
                Captured.UnionWith(CapturedByLambda(cfg, anonymousFunction));
            }
        }

        private HashSet<ISymbol> CapturedByLambda(ControlFlowGraph cfg, IFlowAnonymousFunctionOperationWrapper anonymousFunction)
        {
            owner.capturedByLambda ??= [];
            if (!owner.capturedByLambda.TryGetValue(anonymousFunction, out var captured))
            {
                captured = [];
                owner.capturedByLambda.Add(anonymousFunction, captured);
                // A fresh dedup set per top-level lambda: reusing one across sibling lambdas would attribute a shared local function's
                // captures to only whichever lambda descends into it first, silently dropping them from the others.
                CollectCaptured(cfg.GetAnonymousFunctionControlFlowGraph(anonymousFunction, owner.Cancel), captured, []);
            }
            return captured;
        }

        private void CollectCaptured(ControlFlowGraph cfg, HashSet<ISymbol> result, HashSet<ISymbol> processedLocalFunctions)
        {
            foreach (var operation in cfg.Blocks.SelectMany(x => x.OperationsAndBranchValue).SelectMany(x => x.DescendantsAndSelf()))
            {
                var symbols = owner.ParameterOrLocalSymbols(operation);
                if (symbols.Any())
                {
                    result.UnionWith(symbols);
                }
                else if (operation.AsFlowAnonymousFunction is { } flowAnonymousFunction)
                {
                    result.UnionWith(CapturedByLambda(cfg, flowAnonymousFunction));
                }
                else if (operation.AsInvocation is { } invocation)
                {
                    CollectCapturedLocalFunction(cfg, invocation.TargetMethod, result, processedLocalFunctions);
                }
                else if (operation.AsMethodReference is { } methodReference)
                {
                    CollectCapturedLocalFunction(cfg, methodReference.Method, result, processedLocalFunctions);
                }
            }
        }

        private void CollectCapturedLocalFunction(ControlFlowGraph cfg, IMethodSymbol method, HashSet<ISymbol> result, HashSet<ISymbol> processedLocalFunctions)
        {
            if (HandleLocalFunction(processedLocalFunctions, method) is { } localFunction)
            {
                CollectCaptured(cfg.FindLocalFunctionCfgInScope(localFunction, owner.Cancel), result, processedLocalFunctions);
            }
        }

        private void ProcessLocalFunction(ControlFlowGraph cfg, IMethodSymbol method)
        {
            if (HandleLocalFunction(ProcessedLocalFunctions, method) is { } localFunction)
            {
                var localFunctionCfg = cfg.FindLocalFunctionCfgInScope(localFunction, owner.Cancel);
                foreach (var block in localFunctionCfg.Blocks.Reverse())    // Simplified approach, ignoring branching and try/catch/finally flows
                {
                    ProcessBlock(localFunctionCfg, block);
                }
            }
        }
    }
}
