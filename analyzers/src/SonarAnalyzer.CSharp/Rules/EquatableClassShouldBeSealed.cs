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

namespace SonarAnalyzer.CSharp.Rules;

[DiagnosticAnalyzer(LanguageNames.CSharp)]
public sealed class EquatableClassShouldBeSealed : SonarDiagnosticAnalyzer
{
    internal const string DiagnosticId = "S4035";
    private const string MessageFormat = "{0}";
    private const string EqualsMethodName = nameof(object.Equals);

    private static readonly DiagnosticDescriptor Rule = DescriptorFactory.Create(DiagnosticId, MessageFormat);

    public override ImmutableArray<DiagnosticDescriptor> SupportedDiagnostics { get; } = ImmutableArray.Create(Rule);

    protected override void Initialize(SonarAnalysisContext context) =>
        context.RegisterNodeAction(
            c =>
            {
                var classDeclaration = (ClassDeclarationSyntax)c.Node;
                var classSymbol = c.Model.GetDeclaredSymbol(classDeclaration);

                if (classSymbol is { IsSealed: false, IsStatic: false, IsPubliclyAccessible: true }
                    && !classDeclaration.Identifier.IsMissing
                    && HasAnyInvalidIEquatableEqualsMethod(classSymbol))
                {
                    c.ReportIssue(Rule, classDeclaration.Identifier, Message(classSymbol, classDeclaration.Identifier.ValueText));
                }
            },
            SyntaxKind.ClassDeclaration);

    private static string Message(INamedTypeSymbol classSymbol, string className) =>
        classSymbol switch
        {
            { IsAbstract: false } => $"Seal class '{className}' or implement 'IEqualityComparer<T>' instead.",
            _ when HasIEquatableWithoutOwnEqualsMethod(classSymbol) => "Implement 'IEqualityComparer<T>' instead.",
            _ => $"Make 'Equals' virtual in class '{className}' or implement 'IEqualityComparer<T>' instead."
        };

    private static bool HasAnyInvalidIEquatableEqualsMethod(INamedTypeSymbol classSymbol)
    {
        var equatableInterfacesByTypeName = EquatableInterfacesByTypeName(classSymbol);
        var equalsMethodsByTypeName = EqualsMethodsByTypeName(classSymbol);

        // Checks whether any IEquatable<T> has no implementation OR a non-virtual non-abstract implementation
        var hasAnyConcreteImplementation = equatableInterfacesByTypeName
            .Select(x => equalsMethodsByTypeName.GetValueOrDefault(x.Key))
            .Any(x => x is null || !(x.IsVirtual || x.IsAbstract));
        if (hasAnyConcreteImplementation)
        {
            return true;
        }

        // For all Equals(T) not a IEquatable<T> implementation checks if any is non-virtual
        var unprocessedTypeNames = equalsMethodsByTypeName.Keys.Except(equatableInterfacesByTypeName.Keys);
        return unprocessedTypeNames.Any(x => !equalsMethodsByTypeName[x].IsVirtual);
    }

    private static bool HasIEquatableWithoutOwnEqualsMethod(INamedTypeSymbol classSymbol) =>
        EquatableInterfacesByTypeName(classSymbol).Keys.Except(EqualsMethodsByTypeName(classSymbol).Keys).Any();

    private static Dictionary<string, INamedTypeSymbol> EquatableInterfacesByTypeName(INamedTypeSymbol classSymbol) =>
        classSymbol.Interfaces
            .Where(IsCompilableIEquatableTSymbol)
            .ToDictionary(x => x.TypeArguments[0].Name, x => x);

    private static Dictionary<string, IMethodSymbol> EqualsMethodsByTypeName(INamedTypeSymbol classSymbol) =>
        classSymbol.GetMembers(EqualsMethodName)
            .OfType<IMethodSymbol>()
            .Where(IsIEquatableEqualsMethodCandidate)
            .ToDictionary(x => x.Parameters[0].Type.Name, x => x);

    private static bool IsCompilableIEquatableTSymbol(INamedTypeSymbol namedTypeSymbol) =>
        namedTypeSymbol.ConstructedFrom.Is(KnownType.System_IEquatable_T)
        && namedTypeSymbol.TypeArguments.Length == 1;

    private static bool IsIEquatableEqualsMethodCandidate(IMethodSymbol methodSymbol) =>
        methodSymbol.MethodKind == MethodKind.Ordinary
        && methodSymbol.Name == EqualsMethodName
        && methodSymbol.IsPubliclyAccessible
        && !methodSymbol.IsOverride
        && methodSymbol.ReturnType.Is(KnownType.System_Boolean)
        && methodSymbol.Parameters.Length == 1;
}
