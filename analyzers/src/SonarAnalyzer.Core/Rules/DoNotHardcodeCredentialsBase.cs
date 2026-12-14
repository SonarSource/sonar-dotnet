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

using System.Security;
using System.Text.RegularExpressions;
using SonarAnalyzer.CFG.Extensions;
using SonarAnalyzer.Core.Trackers;

namespace SonarAnalyzer.Core.Rules;

public abstract class DoNotHardcodeCredentialsBase<TSyntaxKind> : DoNotHardcodeBase<TSyntaxKind>
    where TSyntaxKind : struct, Enum
{
    private const string MessageFormat = "{0}";
    private const string MessageHardcodedPassword = "Please review this hard-coded password.";
    private const string MessageFormatCredential = @"""{0}"" detected here, make sure this is not a hard-coded credential.";
    private const string MessageUriUserInfo = "Review this hard-coded URI, which may contain a credential.";
    private const string DefaultCredentialWords = "password, passwd, pwd, passphrase";

    private static readonly Regex UriUserInfoPattern = CreateUriUserInfoPattern();

    protected abstract void InitializeActions(SonarParametrizedAnalysisContext context);
    protected abstract bool IsSecureStringAppendCharFromConstant(SyntaxNode argumentNode, SemanticModel model);

    [RuleParameter("credentialWords", PropertyType.String, "Comma separated list of words identifying potential credentials", DefaultCredentialWords)]
    public string CredentialWords { get => FilterWords; set => FilterWords = value; }

    public override ImmutableArray<DiagnosticDescriptor> SupportedDiagnostics => ImmutableArray.Create(rule);
    protected override string DiagnosticId => "S2068";

    protected DoNotHardcodeCredentialsBase()
    {
        rule = Language.CreateDescriptor(DiagnosticId, MessageFormat);
        CredentialWords = DefaultCredentialWords;   // Property will initialize multiple state variables
    }

    protected override void ExtractKeyWords(string value)
    {
        keyWords = value;
        splitKeyWords = SplitKeyWordsByComma(keyWords);
        var credentialWordsPattern = splitKeyWords.Select(Regex.Escape).JoinStr("|");
        // No suffix capture here: it would be greedy to the end of the string, so a single match would consume the whole remainder and
        // Regex.Matches could never find a later, distinct credential assignment. EmbeddedWords instead slices the suffix per match itself.
        keyWordPattern = new Regex($@"(?<credential>{credentialWordsPattern})\s*=\s*", RegexOptions.IgnoreCase, RegexTimeout);
    }

    protected sealed override void Initialize(SonarParametrizedAnalysisContext context)
    {
        var input = new TrackerInput(context, rule);

        var oc = Language.Tracker.ObjectCreation;
        oc.Track(
            input,
            [MessageHardcodedPassword],
            oc.MatchConstructor(KnownType.System_Net_NetworkCredential),
            oc.ArgumentAtIndexIs(1, KnownType.System_String),
            oc.ArgumentAtIndexIsConst(1));

        oc.Track(
            input,
            [MessageHardcodedPassword],
            oc.MatchConstructor(KnownType.System_Security_Cryptography_PasswordDeriveBytes),
            oc.ArgumentAtIndexIs(0, KnownType.System_String),
            oc.ArgumentAtIndexIsConst(0));

        var pa = Language.Tracker.PropertyAccess;
        pa.Track(
            input,
            [MessageHardcodedPassword],
            pa.MatchSetter(),
            pa.AssignedValueIsConstant(),
            pa.MatchProperty(new MemberDescriptor(KnownType.System_Net_NetworkCredential, "Password")));

        var inv = Language.Tracker.Invocation;
        inv.Track(
            input,
            [MessageHardcodedPassword],
            inv.MatchMethod(new MemberDescriptor(KnownType.System_Security_SecureString, nameof(SecureString.AppendChar))),
            inv.ArgumentAtIndexIs(0, IsSecureStringAppendCharFromConstant));

        InitializeActions(context);
        context.RegisterCompilationAction(CheckWebConfig);
        context.RegisterCompilationAction(CheckAppSettings);
        context.RegisterCompilationAction(CheckLaunchSettings);
    }

    // Code: skips constants named after their own value, see RepeatsNameWord.
    protected override string FindIssue(string variableName, string variableValue) =>
        RepeatsNameWord(variableName, variableValue) ? UserInfoIssue(variableValue) : FindIssue(NameWords(variableName), variableValue);

    // appsettings.*.json, launchSettings.json: a known non-secret value (placeholder, ...) is not a credential, whatever the name says.
    protected override string FindAppSettingsIssue(string propertyName, string propertyValue) =>
        FindIssue(SecretExclusionPatterns.IsKnownNonSecret(propertyValue) ? [] : NameWords(propertyName), propertyValue);

    // web.config: same as appsettings without the known non-secret rule.
    protected override string FindWebConfigIssue(string name, string value) =>
        FindIssue(NameWords(name), value);

    private string FindIssue(IEnumerable<string> nameMatch, string value)
    {
        if (string.IsNullOrWhiteSpace(value))
        {
            return null;
        }
        var words = nameMatch.Concat(EmbeddedWords(value)).Distinct(StringComparer.OrdinalIgnoreCase).ToList();   // 1 (name match) + 2 (embedded credentials): one message
        if (words.Count > 0)
        {
            return CredentialMessage(words);
        }
        return UserInfoIssue(value);   // 3 (URI user info), only if 1 and 2 found nothing
    }

    private static string UserInfoIssue(string value) =>
        ContainsUriUserInfo(value) ? MessageUriUserInfo : null;

    // A constant that is named after the word it contains is an alias for a string, not a credential:
    // const string PASSWORD = "Password"; const string CONNECTION_PASSWORD = "connection.password" (sonar-dotnet#2868).
    // Code only. In settings files the value is the configured value, so a word repeated in the name says nothing.
    private bool RepeatsNameWord(string name, string value) =>
        NameWords(name).Any(x => value.IndexOf(x, StringComparison.InvariantCultureIgnoreCase) >= 0);

    private List<string> NameWords(string name) =>
        name.SplitCamelCaseToWords().Intersect(splitKeyWords).ToList();

    private IEnumerable<string> EmbeddedWords(string value)
    {
        // Every credential assignment is inspected independently - excluding one candidate (e.g. as too short) must not hide a later, distinct
        // one. SafeMatches finds every raw occurrence regardless of quoting, so a keyword coincidentally embedded inside an already-identified
        // value (e.g. "pwd=" inside Password="a;pwd=b") is skipped rather than rematched as if it were a second, separate credential.
        var nextAllowedIndex = 0;
        foreach (Match match in keyWordPattern.SafeMatches(value))
        {
            if (match.Index < nextAllowedIndex)
            {
                continue;
            }
            // The classifier expects only the candidate secret, not the rest of the value that happens to follow it (e.g. other key=value pairs after a ';' separator).
            var candidateMatch = SecretCandidateExtractor.ExtractCandidate(value.Substring(match.Index + match.Length), KeywordSeparator);
            // IsValidKeyword is not used here: it re-truncates at ';' internally, which would re-introduce the over-capture ExtractCandidate just resolved for quoted values.
            if (!string.IsNullOrWhiteSpace(candidateMatch.Candidate)
                && !ValidKeywordPattern.SafeIsMatch(candidateMatch.Candidate)
                // Redirect the "this suffix is not a real credential" filtering to the shared secret-exclusion classifier from sonar-analyzer-commons. Ignore placeholders, fake values, etc.
                && !SecretExclusionPatterns.IsKnownNonSecret(candidateMatch.Candidate))
            {
                yield return match.Groups["credential"].Value;
            }
            nextAllowedIndex = match.Index + match.Length + candidateMatch.ConsumedLength;
        }
    }

    // Rule was initially implemented with everything lower (which is wrong) so we have to force lower before reporting to avoid new issues to appear on SQ/SC.
    private static string CredentialMessage(IEnumerable<string> words) =>
        string.Format(MessageFormatCredential, words.Select(x => x.ToLowerInvariant()).JoinAnd());

    private static Regex CreateUriUserInfoPattern()
    {
        const string Rfc3986_Unreserved = "-._~";  // Numbers and letters are embedded in regex itself without escaping
        const string Rfc3986_Pct = "%";
        const string Rfc3986_SubDelims = "!$&'()*+,;=";
        const string UriPasswordSpecialCharacters = Rfc3986_Unreserved + Rfc3986_Pct + Rfc3986_SubDelims;
        // See https://tools.ietf.org/html/rfc3986 Userinfo can contain groups: unreserved | pct-encoded | sub-delims
        var loginGroup = CreateUserInfoGroup("Login");
        var passwordGroup = CreateUserInfoGroup("Password", ":");   // Additional ":" to capture passwords containing it
        return new Regex(@$"\w+:\/\/{loginGroup}:{passwordGroup}@", RegexOptions.Compiled, RegexTimeout);

        static string CreateUserInfoGroup(string name, string additionalCharacters = null) =>
            $@"(?<{name}>[\w\d{Regex.Escape(UriPasswordSpecialCharacters)}{additionalCharacters}]+)";
    }

    private static bool ContainsUriUserInfo(string variableValue)
    {
        var match = UriUserInfoPattern.SafeMatch(variableValue);
        return match.Success
            && match.Groups["Password"].Value is { } password
            && !string.Equals(match.Groups["Login"].Value, password, StringComparison.OrdinalIgnoreCase)
            && password != KeywordSeparator.ToString()
            && !ValidKeywordPattern.SafeIsMatch(password)
            && !SecretExclusionPatterns.IsKnownNonSecret(password);
    }

    protected abstract class CredentialWordsFinderBase<TSyntaxNode>
        where TSyntaxNode : SyntaxNode
    {
        private readonly DoNotHardcodeCredentialsBase<TSyntaxKind> analyzer;

        protected abstract bool ShouldHandle(TSyntaxNode syntaxNode, SemanticModel model);
        protected abstract string VariableName(TSyntaxNode syntaxNode);
        protected abstract string AssignedValue(TSyntaxNode syntaxNode, SemanticModel model);

        protected CredentialWordsFinderBase(DoNotHardcodeCredentialsBase<TSyntaxKind> analyzer) =>
            this.analyzer = analyzer;

        public Action<SonarSyntaxNodeReportingContext> AnalysisAction() =>
            context =>
            {
                var declarator = (TSyntaxNode)context.Node;
                if (ShouldHandle(declarator, context.Model)
                    && AssignedValue(declarator, context.Model) is { } variableValue
                    && analyzer.FindIssue(VariableName(declarator), variableValue) is { } message)
                {
                    context.ReportIssue(analyzer.rule, declarator, message);
                }
            };
    }
}
