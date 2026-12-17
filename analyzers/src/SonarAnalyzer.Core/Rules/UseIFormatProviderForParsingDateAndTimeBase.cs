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

namespace SonarAnalyzer.Core.Rules;

public abstract class UseIFormatProviderForParsingDateAndTimeBase<TSyntaxKind> : SonarDiagnosticAnalyzer<TSyntaxKind>
    where TSyntaxKind : struct, Enum
{
    private const string DiagnosticId = "S6580";

    private static readonly string[] ParseMethodNames =
    [
        nameof(DateTime.Parse),
        nameof(DateTime.ParseExact),
        nameof(DateTime.TryParse),
        nameof(DateTime.TryParseExact)
    ];
    private static readonly KnownType[] TemporalTypes =
    [
        KnownType.System_DateOnly,
        KnownType.System_DateTime,
        KnownType.System_DateTimeOffset,
        KnownType.System_TimeOnly,
        KnownType.System_TimeSpan
    ];

    protected override string MessageFormat => "Use a format provider when parsing date and time.";

    protected UseIFormatProviderForParsingDateAndTimeBase() : base(DiagnosticId) { }

    protected override void Initialize(SonarAnalysisContext context) =>
        context.RegisterNodeAction(
            Language.GeneratedCodeRecognizer,
            c =>
            {
                if (Language.Syntax.NodeIdentifier(c.Node) is { IsMissing: false } identifier
                    && Array.Exists(ParseMethodNames, x => identifier.ValueText.Equals(x, Language.NameComparison))
                    && c.Model.GetSymbolInfo(c.Node) is { Symbol: IMethodSymbol methodSymbol }
                    && TemporalTypes.Any(x => x.Matches(methodSymbol.ReceiverType))
                    && NotUsingFormatProvider(methodSymbol, c.Node))
                {
                    c.ReportIssue(Rule, c.Node);
                }
            },
            Language.SyntaxKind.InvocationExpression);

    private bool NotUsingFormatProvider(IMethodSymbol methodSymbol, SyntaxNode node)
    {
        var parameterLookup = Language.MethodParameterLookup(node, methodSymbol);
        return (!parameterLookup.TryGetSyntax("provider", out var parameter)
                && !parameterLookup.TryGetSyntax("formatProvider", out parameter))
               || Language.Syntax.IsNullLiteral(parameter[0]);
    }
}
