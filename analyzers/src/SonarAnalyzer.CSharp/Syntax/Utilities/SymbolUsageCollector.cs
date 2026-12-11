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

namespace SonarAnalyzer.CSharp.Syntax.Utilities;

/// <summary>
/// Collects all symbol usages from a class declaration. Ignores symbols whose names are not present
/// in the knownSymbolNames collection for performance reasons.
/// </summary>
internal class SymbolUsageCollector : SafeCSharpSyntaxWalker
{
    private const string ServiceDescriptorTypeName = "ServiceDescriptor";

    [Flags]
    private enum SymbolAccess
    {
        None = 0,
        Read = 1,
        Write = 2,
        ReadWrite = Read | Write
    }

    private static readonly ISet<SyntaxKind> IncrementKinds = new HashSet<SyntaxKind>
    {
        SyntaxKind.PostIncrementExpression,
        SyntaxKind.PreIncrementExpression,
        SyntaxKind.PostDecrementExpression,
        SyntaxKind.PreDecrementExpression
    };

    // Microsoft.Extensions.DependencyInjection registration/descriptor methods that carry the implementation type
    // (as their last type or typeof argument) and whose implementation is reflectively instantiated by the container.
    // ServiceCollection extension methods (AddXxx/TryAddXxx) and ServiceDescriptor factory methods (Singleton/Describe/...)
    // share the same shape; TryAddEnumerable / Add(ServiceDescriptor) are covered indirectly via the nested factory call.
    private static readonly ISet<string> ServiceRegistrationMethodNames = new HashSet<string>
    {
        "AddSingleton",
        "AddScoped",
        "AddTransient",
        "AddKeyedSingleton",
        "AddKeyedScoped",
        "AddKeyedTransient",
        "TryAddSingleton",
        "TryAddScoped",
        "TryAddTransient",
        "TryAddKeyedSingleton",
        "TryAddKeyedScoped",
        "TryAddKeyedTransient",
        "Singleton",
        "Scoped",
        "Transient",
        "Describe",
        "KeyedSingleton",
        "KeyedScoped",
        "KeyedTransient",
        "DescribeKeyed",
    };

    private readonly Compilation compilation;
    private readonly HashSet<string> knownSymbolNames;
    private readonly bool hasExtensionBlockIndexers;
    private readonly bool hasIndexers;
    private readonly Dictionary<IMethodSymbol, IMethodSymbol> extensionAccessorsByImplementation;
    private SemanticModel model;

    public ISet<ISymbol> UsedSymbols { get; } = new HashSet<ISymbol>();
    public IDictionary<ISymbol, SymbolUsage> FieldSymbolUsages { get; } = new Dictionary<ISymbol, SymbolUsage>();
    public HashSet<string> DebuggerDisplayValues { get; } = [];
    public Dictionary<IPropertySymbol, AccessorAccess> PropertyAccess { get; } = [];
    public HashSet<ISymbol> PrivateAttributes { get; } = [];
    public HashSet<ISymbol> TypesUsedWithReflection { get; } = [];

    public SymbolUsageCollector(Compilation compilation, ISet<ISymbol> knownSymbols)
    {
        this.compilation = compilation;
        knownSymbolNames = knownSymbols.Select(Name).ToHashSet();
        hasExtensionBlockIndexers = knownSymbols.Any(IsExtensionBlockIndexer);
        hasIndexers = knownSymbols.Any(x => x is IPropertySymbol { IsIndexer: true });
        extensionAccessorsByImplementation = knownSymbols
            .OfType<IPropertySymbol>()
            .Where(x => x.ContainingType.IsExtensionBlock)
            .SelectMany(x => new[] { x.GetMethod, x.SetMethod })
            .Where(x => x?.AssociatedExtensionImplementation is not null)
            .ToDictionary(x => x.AssociatedExtensionImplementation.OriginalDefinition, x => x);
        knownSymbolNames.UnionWith(extensionAccessorsByImplementation.Keys.Select(x => x.Name));
    }

    public override void Visit(SyntaxNode node)
    {
        model = node.EnsureCorrectSemanticModelOrDefault(model ?? compilation.GetSemanticModel(node.SyntaxTree));
        if (model is not null)
        {
            if (node.IsKind(SyntaxKindEx.ImplicitObjectCreationExpression)
                && knownSymbolNames.Contains(ObjectCreationFactory.Create(node).TypeAsString(model)))
            {
                UsedSymbols.UnionWith(Symbols(node));
            }
            else if (node.IsKind(SyntaxKindEx.LocalFunctionStatement)
                && (LocalFunctionStatementSyntaxWrapper)node is { AttributeLists.Count: > 0 }
                && model.GetDeclaredSymbol(node) is IMethodSymbol localFunctionSymbol)
            {
                UsedSymbols.UnionWith(localFunctionSymbol.GetAttributes().Where(x => knownSymbolNames.Contains(x.AttributeClass.Name)).Select(x => x.AttributeClass));
            }
            else if (node.IsKind(SyntaxKindEx.PrimaryConstructorBaseType) && knownSymbolNames.Contains(((PrimaryConstructorBaseTypeSyntaxWrapper)node).Type.GetName()))
            {
                UsedSymbols.UnionWith(Symbols(node));
            }
            // "with(...)" has no type name in the syntax, so the knownSymbolNames filter cannot be applied.
            else if (node.IsKind(SyntaxKindEx.WithElement))
            {
                UsedSymbols.UnionWith(Symbols(node));
            }
            base.Visit(node);
        }
    }

    // TupleExpression "(a, b) = qix"
    // ParenthesizedVariableDesignation "var (a, b) = quix" inside a DeclarationExpression
    public override void VisitAssignmentExpression(AssignmentExpressionSyntax node)
    {
        var leftTupleCount = GetTupleCount(node.Left);
        if (leftTupleCount != 0)
        {
            var assignmentRight = node.Right;
            var namedTypeSymbol = model.GetSymbolInfo(assignmentRight).Symbol?.SymbolType;
            if (namedTypeSymbol is not null)
            {
                var deconstructors = namedTypeSymbol.GetMembers("Deconstruct");
                if (deconstructors.Length == 1)
                {
                    UsedSymbols.Add(deconstructors.First());
                }
                else if (deconstructors.Length > 1 && FindDeconstructor(deconstructors, leftTupleCount) is { } deconstructor)
                {
                    UsedSymbols.Add(deconstructor);
                }
            }
        }
        base.VisitAssignmentExpression(node);

        static int GetTupleCount(ExpressionSyntax assignmentLeft)
        {
            var result = 0;
            if (TupleExpressionSyntaxWrapper.IsInstance(assignmentLeft))
            {
                result = ((TupleExpressionSyntaxWrapper)assignmentLeft).Arguments.Count;
            }
            else if (DeclarationExpressionSyntaxWrapper.IsInstance(assignmentLeft)
                && (DeclarationExpressionSyntaxWrapper)assignmentLeft is { } leftDeclaration
                && ParenthesizedVariableDesignationSyntaxWrapper.IsInstance(leftDeclaration.Designation))
            {
                result = ((ParenthesizedVariableDesignationSyntaxWrapper)leftDeclaration.Designation).Variables.Count;
            }
            return result;
        }

        static ISymbol FindDeconstructor(IEnumerable<ISymbol> deconstructors, int numberOfArguments) =>
            deconstructors.FirstOrDefault(x => x.Parameters.Count() == numberOfArguments && x.DeclaredAccessibility.IsAccessibleOutsideTheType);
    }

    public override void VisitAttribute(AttributeSyntax node)
    {
        // Some members that seem unused might be dynamically accessed through reflection.
        // The DynamicallyAccessedMembersAttribute was introduced to inform tools about such uses.
        // The attribute is not available on NetFramework and we want to enable this mechanism for these users.
        // Therefore, we only check the name, but not the namespace and let the users define their own custom version.
        // https://learn.microsoft.com/en-us/dotnet/api/system.diagnostics.codeanalysis.dynamicallyaccessedmembersattribute
        const string DynamicallyAccessedMembers = "DynamicallyAccessedMembers";
        if (node.GetName() is DynamicallyAccessedMembers or $"{DynamicallyAccessedMembers}Attribute"
            && node is { Parent: AttributeListSyntax { Parent: BaseTypeDeclarationSyntax typeDeclaration } }
            && model.GetDeclaredSymbol(typeDeclaration) is { } typeSymbol)
        {
            TypesUsedWithReflection.Add(typeSymbol);
        }
        else if (model.GetSymbolInfo(node).Symbol is IMethodSymbol { MethodKind: MethodKind.Constructor, ContainingType: ITypeSymbol attribute })
        {
            if (attribute.Is(KnownType.System_Diagnostics_DebuggerDisplayAttribute)
                && node.ArgumentList is not null)
            {
                var arguments = node.ArgumentList.Arguments
                    .Where(IsValueNameOrType)
                    .Select(x => model.GetConstantValue(x.Expression))
                    .Where(x => x.HasValue)
                    .Select(x => x.Value)
                    .OfType<string>();

                DebuggerDisplayValues.UnionWith(arguments);
            }
            else if (attribute.EffectiveAccessibility == Accessibility.Private)
            {
                PrivateAttributes.Add(attribute);
            }
        }

        base.VisitAttribute(node);

        static bool IsValueNameOrType(AttributeArgumentSyntax a) =>
            a.NameColon is null  // Value
            || a.NameColon.Name.Identifier.ValueText == "Value"
            || a.NameColon.Name.Identifier.ValueText == "Name"
            || a.NameColon.Name.Identifier.ValueText == "Type";
    }

    public override void VisitIdentifierName(IdentifierNameSyntax node)
    {
        if (IsKnownIdentifier(node.Identifier))
        {
            var symbols = Symbols(node);
            TryStoreFieldAccess(node, symbols);
            UsedSymbols.UnionWith(symbols);
            TryStorePropertyAccess(node, symbols);
            StoreExtensionAccessorImplementationUsages(symbols);
        }
        base.VisitIdentifierName(node);
    }

    public override void VisitObjectCreationExpression(ObjectCreationExpressionSyntax node)
    {
        var typeName = node.Type.GetName();
        if (knownSymbolNames.Contains(typeName))
        {
            UsedSymbols.UnionWith(Symbols(node));
        }
        // Descriptor-constructor form: services.Add(new ServiceDescriptor(typeof(TService), typeof(TImplementation), lifetime)).
        // The factory-method form (ServiceDescriptor.Singleton<...>()) is handled by VisitInvocationExpression instead.
        else if (typeName == ServiceDescriptorTypeName
            && model.GetSymbolInfo(node).Symbol is IMethodSymbol { ContainingType: { } containingType } descriptorConstructor
            && containingType.Is(KnownType.Microsoft_Extensions_DependencyInjection_ServiceDescriptor))
        {
            MarkRegisteredImplementationConstructorsAsUsed(node.ArgumentList, descriptorConstructor);
        }
        base.VisitObjectCreationExpression(node);
    }

    public override void VisitGenericName(GenericNameSyntax node)
    {
        if (IsKnownIdentifier(node.Identifier))
        {
            var symbols = Symbols(node);
            UsedSymbols.UnionWith(symbols);
            StoreExtensionAccessorImplementationUsages(symbols);
        }
        base.VisitGenericName(node);
    }

    public override void VisitInvocationExpression(InvocationExpressionSyntax node)
    {
        // When a type is registered with Microsoft.Extensions.DependencyInjection, the container reflectively invokes
        // its constructor. Only the constructor is used this way, so we mark just the constructors (not the whole type):
        // other unused private members of the registered type must still be reported.
        // The cheap syntactic name check comes first to avoid resolving the symbol on every invocation.
        if (ServiceRegistrationMethodNames.Contains(node.GetName())
            && model.GetSymbolInfo(node).Symbol is IMethodSymbol method
            && method.ContainingType.IsAny(
                KnownType.Microsoft_Extensions_DependencyInjection_ServiceCollectionServiceExtensions,
                KnownType.Microsoft_Extensions_DependencyInjection_Extensions_ServiceCollectionDescriptorExtensions,
                KnownType.Microsoft_Extensions_DependencyInjection_ServiceDescriptor))
        {
            // Generic overloads: AddSingleton<TService, TImplementation>() / AddSingleton<TImplementation>().
            // The implementation is always the last type argument. The (optional) first one is the service type, which
            // may be an abstract base or interface and is intentionally ignored: its constructor is invoked through the
            // implementation types that derive from it.
            if (method.TypeArguments.Length > 0)
            {
                MarkConstructorsAsUsed(method.TypeArguments[method.TypeArguments.Length - 1]);
            }
            // typeof-based overloads: AddSingleton(typeof(TService), typeof(TImplementation)) / AddSingleton(typeof(TImplementation)).
            // Factory overloads AddSingleton<TService>(sp => new TImplementation()) need no handling: the explicit "new" is already a recorded use.
            else
            {
                MarkRegisteredImplementationConstructorsAsUsed(node.ArgumentList, method);
            }
        }
        base.VisitInvocationExpression(node);
    }

    public override void VisitElementAccessExpression(ElementAccessExpressionSyntax node)
    {
        if (node.Expression.IsKind(SyntaxKind.ThisExpression)
            || knownSymbolNames.Contains(node.Expression.GetIdentifier()?.ValueText)
            || knownSymbolNames.Contains(model.GetTypeInfo(node.Expression).Type?.Name)
            || hasIndexers)
        {
            StoreIndexerUsage(node, Symbols(node));
        }
        else
        {
            TryStoreExtensionIndexerUsage(node);
        }
        base.VisitElementAccessExpression(node);
    }

    public override void VisitElementBindingExpression(ElementBindingExpressionSyntax node)
    {
        TryStoreExtensionIndexerUsage(node);
        base.VisitElementBindingExpression(node);
    }

    public override void VisitImplicitElementAccess(ImplicitElementAccessSyntax node)
    {
        TryStoreExtensionIndexerUsage(node);
        base.VisitImplicitElementAccess(node);
    }

    public override void VisitConstructorInitializer(ConstructorInitializerSyntax node)
    {
        // In this case (":base()") we cannot check at the syntax level if the constructor name is in the list
        // of known names so we have to check for symbols.
        UsedSymbols.UnionWith(Symbols(node));
        base.VisitConstructorInitializer(node);
    }

    public override void VisitInitializerExpression(InitializerExpressionSyntax node)
    {
        // Collection initializers implicitly call Add() methods that don't appear in the syntax tree.
        if (node.IsKind(SyntaxKind.CollectionInitializerExpression) && knownSymbolNames.Contains("Add"))
        {
            UsedSymbols.UnionWith(node.Expressions.SelectMany(x => ResolveSymbols(model.GetCollectionInitializerSymbolInfo(x))));
        }
        base.VisitInitializerExpression(node);
    }

    public override void VisitConstructorDeclaration(ConstructorDeclarationSyntax node)
    {
        // We are visiting a ctor with no initializer and the compiler will automatically
        // call the default constructor of the type if declared, or the base type if the
        // current type does not declare a default constructor.
        if (node.Initializer is null && IsKnownIdentifier(node.Identifier))
        {
            var constructor = model.GetDeclaredSymbol(node);
            var implicitlyCalledConstructor = ImplicitlyCalledConstructor(constructor);
            if (implicitlyCalledConstructor is not null)
            {
                UsedSymbols.Add(implicitlyCalledConstructor);
            }
        }
        base.VisitConstructorDeclaration(node);
    }

    public override void VisitVariableDeclarator(VariableDeclaratorSyntax node)
    {
        if (IsKnownIdentifier(node.Identifier))
        {
            var usage = FieldSymbolUsage(model.GetDeclaredSymbol(node));
            usage.Declaration = node;
            if (node.Initializer is not null)
            {
                usage.Initializer = node;
            }
        }
        base.VisitVariableDeclarator(node);
    }

    public override void VisitPropertyDeclaration(PropertyDeclarationSyntax node)
    {
        if (node.Initializer is not null && IsKnownIdentifier(node.Identifier))
        {
            var symbol = model.GetDeclaredSymbol(node);
            UsedSymbols.Add(symbol);
            StorePropertyAccess(symbol, AccessorAccess.Set);
        }
        base.VisitPropertyDeclaration(node);
    }

    // Resolves the implementation type from a DI registration and marks its constructors as used.
    // The implementation is bound to the "implementationType" parameter, or to "serviceType" when the service
    // registers itself (single-Type overloads). Resolving by parameter name (rather than taking the last typeof
    // argument) keeps working when the arguments are passed by name in a different order, e.g.
    // AddSingleton(implementationType: typeof(Impl), serviceType: typeof(IService)).
    // Known limitation: an indirect typeof (var t = typeof(Impl); AddSingleton(t)) is not resolved.
    // See https://sonarsource.atlassian.net/browse/NET-4203
    private void MarkRegisteredImplementationConstructorsAsUsed(ArgumentListSyntax argumentList, IMethodSymbol method)
    {
        if (argumentList is null)
        {
            return;
        }
        var parameterLookup = new CSharpMethodParameterLookup(argumentList, method);
        if ((TypeOfArgument("implementationType") ?? TypeOfArgument("serviceType")) is { } typeOf
            && model.GetTypeInfo(typeOf.Type).Type is { } implementationType)
        {
            MarkConstructorsAsUsed(implementationType);
        }

        TypeOfExpressionSyntax TypeOfArgument(string parameterName) =>
            parameterLookup.TryGetSyntax(parameterName, out var expressions)
                ? expressions.OfType<TypeOfExpressionSyntax>().FirstOrDefault()
                : null;
    }

    private void MarkConstructorsAsUsed(ITypeSymbol type)
    {
        // All instance constructors are marked regardless of accessibility: we cannot know which one the container
        // selects, and while MS DI requires a public constructor, other containers accept non-public ones too.
        if (type.OriginalDefinition is INamedTypeSymbol namedType)
        {
            UsedSymbols.UnionWith(namedType.InstanceConstructors.Select(x => x.OriginalDefinition));
        }
    }

    private SymbolAccess ParentAccessType(SyntaxNode node) =>
        node.Parent switch
        {
            // (node)
            ParenthesizedExpressionSyntax parenthesizedExpression => ParentAccessType(parenthesizedExpression),
            // node;
            ExpressionStatementSyntax => SymbolAccess.None,
            // node(_) : <unexpected>
            InvocationExpressionSyntax invocation => node == invocation.Expression ? SymbolAccess.Read : SymbolAccess.None,
            // _.node : node._
            MemberAccessExpressionSyntax memberAccess => node == memberAccess.Name ? ParentAccessType(memberAccess) : SymbolAccess.Read,
            // _?.node : node?._
            MemberBindingExpressionSyntax memberBinding => node == memberBinding.Name ? ParentAccessType(memberBinding) : SymbolAccess.Read,
            // node ??= _ : _ ??= node
            AssignmentExpressionSyntax assignment when assignment.IsKind(SyntaxKindEx.CoalesceAssignmentExpression) =>
                node == assignment.Left ? SymbolAccess.ReadWrite : SymbolAccess.Read,
            // Ignoring distinction assignmentExpression.IsKind(SyntaxKind.SimpleAssignmentExpression) between
            // "node = _" and "node += _" both are considered as Write and rely on the parent to know if its read.
            //  node = _ : _ = node
            AssignmentExpressionSyntax assignment => node == assignment.Left ? SymbolAccess.Write | ParentAccessType(assignment) : SymbolAccess.Read,
            // Invocation(node), Invocation(out node), Invocation(ref node)
            ArgumentSyntax argument => ArgumentAccessType(argument),
            // node++
            ExpressionSyntax expressionSyntax when expressionSyntax.IsAnyKind(IncrementKinds) => SymbolAccess.Write | ParentAccessType(expressionSyntax),
            // => node
            ArrowExpressionClauseSyntax arrowExpressionClause when arrowExpressionClause.Parent is MethodDeclarationSyntax arrowMethod =>
                    arrowMethod.ReturnType is not null && arrowMethod.ReturnType.IsKnownType(KnownType.Void, model)
                        ? SymbolAccess.None
                        : SymbolAccess.Read,
            _ => SymbolAccess.Read
        };

    private static SymbolAccess ArgumentAccessType(ArgumentSyntax argument) =>
        argument.RefOrOutKeyword.Kind() switch
        {
            // out Type node : out node
            SyntaxKind.OutKeyword => SymbolAccess.Write,
            // ref node
            SyntaxKind.RefKeyword => SymbolAccess.ReadWrite,
            _ => SymbolAccess.Read
        };

    /// <summary>
    /// Given a node, it tries to get the symbol or the candidate symbols (if the compiler cannot find the symbol,
    /// .e.g when the code cannot compile).
    /// </summary>
    /// <returns>List of symbols.</returns>
    private ImmutableArray<ISymbol> Symbols<TSyntaxNode>(TSyntaxNode node) where TSyntaxNode : SyntaxNode =>
        ResolveSymbols(model.GetSymbolInfo(node)).ToImmutableArray();

    private static IEnumerable<ISymbol> ResolveSymbols(SymbolInfo symbolInfo) =>
        new[] { symbolInfo.Symbol }
            .Concat(symbolInfo.CandidateSymbols)
            .Select(OriginalDefinition)
            .WhereNotNull();

    private static ISymbol OriginalDefinition(ISymbol candidateSymbol) =>
        candidateSymbol is IMethodSymbol methodSymbol && methodSymbol.MethodKind == MethodKind.ReducedExtension
            ? methodSymbol.ReducedFrom?.OriginalDefinition
            : candidateSymbol?.OriginalDefinition;

    private void TryStorePropertyAccess(ExpressionSyntax node, IEnumerable<ISymbol> identifierSymbols)
    {
        var propertySymbols = identifierSymbols.OfType<IPropertySymbol>().ToList();
        if (propertySymbols.Any())
        {
            var access = EvaluatePropertyAccesses(node);
            foreach (var propertySymbol in propertySymbols)
            {
                StorePropertyAccess(propertySymbol, access);
            }
        }
    }

    private void StorePropertyAccess(IPropertySymbol propertySymbol, AccessorAccess access)
    {
        if (PropertyAccess.ContainsKey(propertySymbol))
        {
            PropertyAccess[propertySymbol] |= access;
        }
        else
        {
            PropertyAccess[propertySymbol] = access;
        }
    }

    private AccessorAccess EvaluatePropertyAccesses(ExpressionSyntax node)
    {
        var topmostSyntax = TopmostSyntaxWithTheSameSymbol(node);
        return topmostSyntax.Parent switch
        {
            // Prop = value --> set; value = Prop --> get
            AssignmentExpressionSyntax assignment when assignment.IsKind(SyntaxKind.SimpleAssignmentExpression) =>
                assignment.Left == topmostSyntax ? AccessorAccess.Set : AccessorAccess.Get,
            // Prop += value --> get/set
            AssignmentExpressionSyntax => AccessorAccess.Both,
            ArgumentSyntax { IsInTupleAssignmentTarget: true } => AccessorAccess.Set,
            // nameof(Prop) --> get/set
            _ when node.IsInNameOfArgument(model) => AccessorAccess.Both,
            // Prop++ --> get/set
            _ when topmostSyntax.Parent.IsAnyKind(IncrementKinds) => AccessorAccess.Both,
            // any other usage (e.g. Method(Prop), Prop.Foo()) --> get
            _ => AccessorAccess.Get,
        };
    }

    private bool IsKnownIdentifier(SyntaxToken identifier) =>
        knownSymbolNames.Contains(identifier.ValueText);

    private void TryStoreExtensionIndexerUsage(ExpressionSyntax node)
    {
        if (hasIndexers || hasExtensionBlockIndexers)
        {
            var symbols = Symbols(node);
            if (symbols.Any(x => x is IPropertySymbol { IsIndexer: true }))
            {
                StoreIndexerUsage(node, symbols);
            }
        }
    }

    private void StoreIndexerUsage(ExpressionSyntax node, ImmutableArray<ISymbol> symbols)
    {
        UsedSymbols.UnionWith(symbols);
        TryStorePropertyAccess(node, symbols);
    }

    private void StoreExtensionAccessorImplementationUsages(ImmutableArray<ISymbol> symbols)
    {
        foreach (var implementation in symbols.OfType<IMethodSymbol>())
        {
            if (extensionAccessorsByImplementation.TryGetValue(implementation, out var accessor))
            {
                var property = (IPropertySymbol)accessor.AssociatedSymbol;
                UsedSymbols.Add(property);
                StorePropertyAccess(property, accessor.MethodKind == MethodKind.PropertyGet ? AccessorAccess.Get : AccessorAccess.Set);
            }
        }
    }

    private static bool IsExtensionBlockIndexer(ISymbol symbol) =>
        symbol is IPropertySymbol { IsIndexer: true, ContainingType.IsExtensionBlock: true };

    private void TryStoreFieldAccess(IdentifierNameSyntax node, IEnumerable<ISymbol> symbols)
    {
        var access = ParentAccessType(node);
        var fieldSymbolUsagesList = FieldSymbolUsagesList(symbols);
        if (HasFlag(access, SymbolAccess.Read))
        {
            foreach (var symbolUsage in fieldSymbolUsagesList)
            {
                symbolUsage.Readings.Add(node);
            }
        }

        if (HasFlag(access, SymbolAccess.Write))
        {
            foreach (var symbolUsage in fieldSymbolUsagesList)
            {
                symbolUsage.Writings.Add(node);
            }
        }

        static bool HasFlag(SymbolAccess symbolAccess, SymbolAccess flag) => (symbolAccess & flag) != 0;
    }

    private List<SymbolUsage> FieldSymbolUsagesList(IEnumerable<ISymbol> symbols) =>
        symbols.Select(FieldSymbolUsage).ToList();

    private SymbolUsage FieldSymbolUsage(ISymbol symbol) =>
        FieldSymbolUsages.GetOrAdd(symbol, x => new SymbolUsage(x));

    private static SyntaxNode TopmostSyntaxWithTheSameSymbol(SyntaxNode identifier) =>
        // All of the cases below could be parts of invocation or other expressions
        identifier.Parent switch
        {
            // this.identifier or a.identifier or ((a)).identifier, but not identifier.other
            MemberAccessExpressionSyntax memberAccess when memberAccess.Name == identifier => memberAccess.SelfOrTopParenthesizedExpression,
            // this?.identifier or a?.identifier or ((a))?.identifier, but not identifier?.other
            MemberBindingExpressionSyntax memberBinding when memberBinding.Name == identifier => memberBinding.Parent.GetSelfOrTopParenthesizedExpression(),
            // identifier or ((identifier))
            _ => identifier.GetSelfOrTopParenthesizedExpression()
        };

    private static IMethodSymbol ImplicitlyCalledConstructor(IMethodSymbol constructor) =>
        // In case there is no other explicitly called constructor in a constructor declaration
        // the compiler will automatically put a call to the current class' default constructor,
        // or if the declaration is the default constructor or there is no default constructor,
        // the compiler will put a call the base class' default constructor.
        IsDefaultConstructor(constructor)
            ? DefaultConstructor(constructor.ContainingType.BaseType)
            : DefaultConstructor(constructor.ContainingType) ?? DefaultConstructor(constructor.ContainingType.BaseType);

    private static IMethodSymbol DefaultConstructor(INamedTypeSymbol namedType) =>
        // See https://github.com/SonarSource/sonar-dotnet/issues/3155
        namedType?.InstanceConstructors.FirstOrDefault(IsDefaultConstructor);

    private static bool IsDefaultConstructor(IMethodSymbol constructor) =>
        constructor.Parameters.Length == 0;

    private static string Name(ISymbol symbol) =>
        symbol.IsConstructor ? symbol.ContainingType.Name : symbol.Name;
}
