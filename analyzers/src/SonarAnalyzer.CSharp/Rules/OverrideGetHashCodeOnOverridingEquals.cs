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
public sealed class OverrideGetHashCodeOnOverridingEquals : SonarDiagnosticAnalyzer
{
    internal const string DiagnosticId = "S1206";
    private const string MessageFormat = "This {0} overrides '{1}' and should therefore also override '{2}'.";

    private static readonly DiagnosticDescriptor Rule = DescriptorFactory.Create(DiagnosticId, MessageFormat);

    public override ImmutableArray<DiagnosticDescriptor> SupportedDiagnostics { get; } = ImmutableArray.Create(Rule);

    protected override void Initialize(SonarAnalysisContext context) =>
        context.RegisterNodeAction(
            c =>
            {
                var declaration = (TypeDeclarationSyntax)c.Node;
                var typeSymbol = c.Model.GetDeclaredSymbol(declaration);
                if (typeSymbol is null)
                {
                    return;
                }

                var overridenMethods = typeSymbol.GetMembers()
                    .OfType<IMethodSymbol>()
                    .Where(method => method.IsObjectEquals() || method.IsObjectGetHashCode())
                    .Select(method => method.Name)
                    .ToList();
                if (overridenMethods.Count is 0 or 2)
                {
                    return;
                }

                c.ReportIssue(Rule, declaration.Identifier, declaration.Keyword.ValueText, overridenMethods[0], MissingMethodName(overridenMethods[0]));
            },
            // Records are excluded on purpose: the compiler already rejects overriding Equals(object) on them (CS0111) and warns on a typed Equals without GetHashCode (CS8851),
            // while a record overriding only GetHashCode is allowed and treated as compliant.
            TypeDeclarations.Of(TypeDeclarationKinds.Class | TypeDeclarationKinds.Struct | TypeDeclarationKinds.Union));

    private static string MissingMethodName(string overridenMethodName) =>
        overridenMethodName == nameof(object.Equals)
            ? nameof(object.GetHashCode)
            : nameof(object.Equals);
}
