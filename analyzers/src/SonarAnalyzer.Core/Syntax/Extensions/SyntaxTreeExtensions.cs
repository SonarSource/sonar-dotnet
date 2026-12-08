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

using System.IO;
using System.Runtime.CompilerServices;
using Roslyn.Utilities;

namespace SonarAnalyzer.Core.Syntax.Extensions;

public static class SyntaxTreeExtensions
{
    private static readonly ConditionalWeakTable<SyntaxTree, object> GeneratedCodeCache = new();

    extension(SyntaxTree tree)
    {
        public string OriginalFilePath
        {
            get
            {
                var files = tree.GetRoot().DescendantNodes(_ => true, true).Select(FileFromDirective).Where(static x => x is not null);
                // Since .NET 11, *_razor.decl.g.cs files start with the @using directives inherited from _Imports.razor files.
                return (tree.EndsWith("_razor.decl.g.cs") ? files.FirstOrDefault(static x => !IsRazorImportsFile(x)) : files.FirstOrDefault()) ?? tree.FilePath;
            }
        }

        public SemanticModel SemanticModelOrDefault(SemanticModel model)
        {
            // See https://github.com/dotnet/roslyn/issues/18730
            if (tree == model.SyntaxTree)
            {
                return model;
            }

            return model.Compilation.ContainsSyntaxTree(tree)
                ? model.Compilation.GetSemanticModel(tree)
                : null;
        }

        [PerformanceSensitive("https://github.com/SonarSource/sonar-dotnet/issues/7439", AllowCaptures = false, AllowGenericEnumeration = false, AllowImplicitBoxing = false)]
        public bool IsGenerated(GeneratedCodeRecognizer generatedCodeRecognizer)
        {
            if (tree is null)
            {
                return false;
            }
            else
            {
                return GeneratedCodeCache.TryGetValue(tree, out var result)
                    ? (bool)result
                    : IsGeneratedGetOrAdd(tree, generatedCodeRecognizer);
            }
        }

        public bool IsConsideredGenerated(GeneratedCodeRecognizer generatedCodeRecognizer, bool isRazorAnalysisEnabled) =>
            isRazorAnalysisEnabled
                ? tree.IsGenerated(generatedCodeRecognizer) && !GeneratedCodeRecognizer.IsRazorGeneratedFile(tree)
                : tree.IsGenerated(generatedCodeRecognizer);

        public bool EndsWith(string suffix) =>
            tree.FilePath.EndsWith(suffix, StringComparison.OrdinalIgnoreCase);
    }

    internal static string FileFromDirective(SyntaxNode node)
    {
        return node switch
        {
            Microsoft.CodeAnalysis.CSharp.Syntax.PragmaChecksumDirectiveTriviaSyntax { File: { } file } => FileOrNull(file),
            Microsoft.CodeAnalysis.CSharp.Syntax.LineDirectiveTriviaSyntax { File: { } file } => FileOrNull(file),
            _ when LineSpanDirectiveTriviaSyntaxWrapper.IsInstance(node) => FileOrNull(LineSpanDirectiveTriviaSyntaxWrapper.From(node).File),
            _ => null,
        };

        static string FileOrNull(SyntaxToken file) =>
            file is { IsMissing: false, RawKind: not (int)Microsoft.CodeAnalysis.CSharp.SyntaxKind.None } ? file.ValueText : null;
    }

    private static bool IsGeneratedGetOrAdd(SyntaxTree tree, GeneratedCodeRecognizer generatedCodeRecognizer) =>
        (bool)GeneratedCodeCache.GetValue(tree, x => generatedCodeRecognizer.IsGenerated(x));

    // Razor directives can contain Windows-style paths on Unix, where Path.GetFileName would include the '\\' in the filename.
    private static bool IsRazorImportsFile(string path) =>
        Path.GetFileName(path.Replace('\\', Path.DirectorySeparatorChar)).Equals("_Imports.razor", StringComparison.OrdinalIgnoreCase);
}
