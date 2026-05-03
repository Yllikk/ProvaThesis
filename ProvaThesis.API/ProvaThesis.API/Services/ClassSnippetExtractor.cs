using System.Text.RegularExpressions;
using ProvaThesis.API.Services.Abstractions;

namespace ProvaThesis.API.Services;

/// <summary>Heuristic extraction of full type declarations from source; suitable for thesis-scale inputs.</summary>
public sealed partial class ClassSnippetExtractor : IClassSnippetExtractor
{
    private static readonly string[] ModuleSuffixes =
    [
        "Controller",
        "Repository",
        "Repo",
        "Service",
        "Entity",
        "Model",
        "DTO",
        "Dto"
    ];

    public IReadOnlyList<ExtractedClassSnippet> Extract(string source, string fileExtension)
    {
        if (string.IsNullOrWhiteSpace(source))
        {
            return Array.Empty<ExtractedClassSnippet>();
        }

        var extNorm = fileExtension.StartsWith('.') ? fileExtension : "." + fileExtension;
        var matches = extNorm.ToLowerInvariant() switch
        {
            ".cs" => FindDeclarationsCs(source),
            ".java" => FindDeclarationsJava(source),
            ".ts" => FindDeclarationsTypeScript(source),
            _ => Array.Empty<DeclarationMatch>()
        };

        if (matches.Count == 0)
        {
            return Array.Empty<ExtractedClassSnippet>();
        }

        var ranges = new List<TypeRange>();
        var lastEnd = 0;
        foreach (var m in matches.OrderBy(m => m.Start))
        {
            if (m.Start < lastEnd)
            {
                continue;
            }

            if (!TryGetBodyRange(source, m, out var endExclusive))
            {
                continue;
            }

            if (endExclusive <= m.Start)
            {
                continue;
            }

            ranges.Add(new TypeRange(m.ClassName, m.Start, endExclusive));
            lastEnd = endExclusive;
        }

        if (ranges.Count == 0)
        {
            return Array.Empty<ExtractedClassSnippet>();
        }

        return MergePartials(source, ranges);
    }

    /// <summary>Infers a module segment from a type name (e.g. <c>UserController</c> → <c>User</c>).</summary>
    public static string DeriveModuleFromClassName(string className) => DeriveModuleName(className);

    public static string NormalizeInterfaceName(string typeNameWithoutExtension)
    {
        if (string.IsNullOrWhiteSpace(typeNameWithoutExtension))
        {
            return typeNameWithoutExtension;
        }

        // Treat "IMovieService" / "IMovie" as an interface marker only when "I" is followed by an uppercase letter.
        // This avoids mangling names like "IdentityUser".
        if (typeNameWithoutExtension.Length >= 2
            && typeNameWithoutExtension[0] == 'I'
            && char.IsUpper(typeNameWithoutExtension[1]))
        {
            return typeNameWithoutExtension[1..];
        }

        return typeNameWithoutExtension;
    }

    /// <summary>
    /// Derives a module name by stripping known suffixes then taking the first PascalCase segment
    /// (e.g. HybridRecommender → Hybrid, RatingCalculator → Rating).
    /// </summary>
    public static string GetModuleNameFromClassName(string className)
    {
        var normalized = NormalizeInterfaceName(className);
        normalized = RemoveKnownSuffixes(normalized);
        if (string.IsNullOrWhiteSpace(normalized))
        {
            return "Unknown";
        }

        // Acronym-first names: "MLRecommendation" -> "ML"
        if (normalized.Length >= 2 && char.IsUpper(normalized[0]) && char.IsUpper(normalized[1]))
        {
            var j = 1;
            while (j < normalized.Length && char.IsUpper(normalized[j]))
            {
                j++;
            }

            if (j < normalized.Length && char.IsLower(normalized[j]) && j - 1 >= 2)
            {
                return normalized[..(j - 1)];
            }

            return normalized[..j];
        }

        // Regular PascalCase: first segment ends where an uppercase letter follows a lowercase letter.
        for (var i = 1; i < normalized.Length; i++)
        {
            if (char.IsUpper(normalized[i]) && char.IsLower(normalized[i - 1]))
            {
                return normalized[..i];
            }
        }

        return normalized;
    }

    private static IReadOnlyList<ExtractedClassSnippet> MergePartials(string source, List<TypeRange> ranges)
    {
        var ordered = ranges.OrderBy(r => r.Start).ToList();
        var groups = new Dictionary<string, List<TypeRange>>(StringComparer.Ordinal);
        foreach (var r in ordered)
        {
            if (!groups.TryGetValue(r.ClassName, out var list))
            {
                list = [];
                groups[r.ClassName] = list;
            }

            list.Add(r);
        }

        var result = new List<ExtractedClassSnippet>();
        foreach (var kv in groups)
        {
            var className = kv.Key;
            var parts = kv.Value;
            var merged = string.Join(Environment.NewLine + Environment.NewLine,
                parts.OrderBy(p => p.Start).Select(p => source.AsSpan(p.Start, p.End - p.Start).ToString().TrimEnd()));
            if (merged.Length == 0)
            {
                continue;
            }

            var module = DeriveModuleName(className);
            result.Add(new ExtractedClassSnippet(className, module, merged));
        }

        return result;
    }

    private static string DeriveModuleName(string typeNameWithoutExtension)
    {
        return GetModuleNameFromClassName(typeNameWithoutExtension);
    }

    private static string RemoveKnownSuffixes(string name)
    {
        if (string.IsNullOrWhiteSpace(name))
        {
            return name;
        }

        foreach (var suffix in ModuleSuffixes)
        {
            if (name.EndsWith(suffix, StringComparison.Ordinal) && name.Length > suffix.Length)
            {
                return name[..^suffix.Length];
            }
        }

        return name;
    }

    private static bool TryGetBodyRange(string text, DeclarationMatch decl, out int endExclusive)
    {
        endExclusive = 0;
        var i = decl.HeaderEnd;
        i = SkipWhitespace(text, i);
        if (i >= text.Length)
        {
            return false;
        }

        if (text[i] == '(')
        {
            i = SkipBalanced(text, i, '(', ')');
            if (i < 0)
            {
                return false;
            }

            i = SkipWhitespace(text, i);
        }

        while (i < text.Length && text[i] != '{' && text[i] != ';')
        {
            if (text[i] == ':')
            {
                i++;
                continue;
            }

            if (char.IsWhiteSpace(text[i]))
            {
                i++;
                continue;
            }

            if (IsIdentifierChar(text[i]))
            {
                i = SkipIdentifierList(text, i);
                continue;
            }

            if (text[i] == '<')
            {
                i = SkipBalanced(text, i, '<', '>');
                if (i < 0)
                {
                    return false;
                }

                continue;
            }

            if (text[i] == ',')
            {
                i++;
                continue;
            }

            i++;
        }

        if (i >= text.Length)
        {
            return false;
        }

        if (text[i] == ';')
        {
            endExclusive = i + 1;
            return true;
        }

        if (text[i] != '{')
        {
            var brace = text.IndexOf('{', decl.HeaderEnd);
            if (brace < 0)
            {
                return false;
            }

            i = brace;
        }

        var close = FindClosingBrace(text, i);
        if (close < 0)
        {
            return false;
        }

        endExclusive = close + 1;
        return true;
    }

    private static int SkipIdentifierList(string text, int start)
    {
        var i = start;
        while (i < text.Length && (IsIdentifierChar(text[i]) || text[i] == '.'))
        {
            i++;
        }

        i = SkipWhitespace(text, i);
        if (i < text.Length && text[i] == '<')
        {
            i = SkipBalanced(text, i, '<', '>');
            if (i < 0)
            {
                return start;
            }
        }

        return i;
    }

    private static bool IsIdentifierChar(char c) => char.IsLetterOrDigit(c) || c == '_';

    private static int SkipWhitespace(string text, int i)
    {
        while (i < text.Length && char.IsWhiteSpace(text[i]))
        {
            i++;
        }

        return i;
    }

    private static int SkipBalanced(string text, int openIndex, char open, char close)
    {
        if (openIndex >= text.Length || text[openIndex] != open)
        {
            return -1;
        }

        var depth = 0;
        for (var i = openIndex; i < text.Length; i++)
        {
            var c = text[i];
            if (c == '"' || c == '\'')
            {
                i = SkipStringLiteral(text, i, c);
                if (i < 0)
                {
                    return -1;
                }

                continue;
            }

            if (c == '/' && i + 1 < text.Length)
            {
                if (text[i + 1] == '/')
                {
                    i = SkipLineComment(text, i);
                    continue;
                }

                if (text[i + 1] == '*')
                {
                    i = SkipBlockComment(text, i);
                    if (i < 0)
                    {
                        return -1;
                    }

                    continue;
                }
            }

            if (c == open)
            {
                depth++;
            }
            else if (c == close)
            {
                depth--;
                if (depth == 0)
                {
                    return i;
                }
            }
        }

        return -1;
    }

    private static int SkipStringLiteral(string text, int i, char quote)
    {
        i++;
        while (i < text.Length)
        {
            var c = text[i];
            if (c == '\\' && i + 1 < text.Length)
            {
                i += 2;
                continue;
            }

            if (c == quote)
            {
                return i;
            }

            i++;
        }

        return text.Length - 1;
    }

    private static int SkipLineComment(string text, int i)
    {
        while (i < text.Length && text[i] != '\n')
        {
            i++;
        }

        return i;
    }

    private static int SkipBlockComment(string text, int i)
    {
        i += 2;
        while (i + 1 < text.Length)
        {
            if (text[i] == '*' && text[i + 1] == '/')
            {
                return i + 2;
            }

            i++;
        }

        return -1;
    }

    private static int FindClosingBrace(string text, int openBraceIndex)
    {
        return SkipBalanced(text, openBraceIndex, '{', '}');
    }

    private readonly record struct DeclarationMatch(string ClassName, int Start, int HeaderEnd);

    private readonly record struct TypeRange(string ClassName, int Start, int End);

    [GeneratedRegex(
        @"(?m)^[ \t]*(?:\[[^\]\r\n]*\][ \t]*)*(?:(?:public|internal|file|private|protected)\s+)*(?:(?:abstract|sealed|static|partial|new|readonly|unsafe)\s+)*(class|interface|record)\s+(\w+)(?:<[^>{}]+>)?",
        RegexOptions.Compiled | RegexOptions.CultureInvariant)]
    private static partial Regex CsDeclaration();

    [GeneratedRegex(
        @"(?m)^[ \t]*(?:(?:public|protected|private)\s+)?(?:(?:abstract|static|final|strictfp)\s+)*(class|interface)\s+(\w+)(?:<[^>{}]+>)?",
        RegexOptions.Compiled | RegexOptions.CultureInvariant)]
    private static partial Regex JavaDeclaration();

    [GeneratedRegex(
        @"(?m)^[ \t]*(?:(?:export|declare)\s+)?(?:(?:abstract|async)\s+)?(?:class|interface)\s+(\w+)(?:<[^>{}]+>)?",
        RegexOptions.Compiled | RegexOptions.CultureInvariant)]
    private static partial Regex TsDeclaration();

    private static IReadOnlyList<DeclarationMatch> FindDeclarationsCs(string source)
    {
        var list = new List<DeclarationMatch>();
        foreach (Match m in CsDeclaration().Matches(source))
        {
            if (!m.Success || m.Groups.Count < 3)
            {
                continue;
            }

            var name = m.Groups[2].Value;
            list.Add(new DeclarationMatch(name, m.Index, m.Index + m.Length));
        }

        return list;
    }

    private static IReadOnlyList<DeclarationMatch> FindDeclarationsJava(string source)
    {
        var list = new List<DeclarationMatch>();
        foreach (Match m in JavaDeclaration().Matches(source))
        {
            if (!m.Success || m.Groups.Count < 3)
            {
                continue;
            }

            var name = m.Groups[2].Value;
            list.Add(new DeclarationMatch(name, m.Index, m.Index + m.Length));
        }

        return list;
    }

    private static IReadOnlyList<DeclarationMatch> FindDeclarationsTypeScript(string source)
    {
        var list = new List<DeclarationMatch>();
        foreach (Match m in TsDeclaration().Matches(source))
        {
            if (!m.Success || m.Groups.Count < 2)
            {
                continue;
            }

            var name = m.Groups[1].Value;
            list.Add(new DeclarationMatch(name, m.Index, m.Index + m.Length));
        }

        return list;
    }
}
