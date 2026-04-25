using System.Text.RegularExpressions;
using ProvaThesis.API.Models.Enums;
using ProvaThesis.API.Services.Abstractions;

namespace ProvaThesis.API.Services;

public sealed partial class CodeChunkingService : ICodeChunkingService
{
    /// <summary>
    /// Basic structure-oriented split: breaks before lines that look like C#/Java/TS type or member declarations.
    /// </summary>
    [GeneratedRegex(
        @"\n(?=[ \t]*(?:public|private|protected|internal)\s+(?:static\s+)?(?:abstract\s+)?(?:async\s+)?(?:virtual\s+)?(?:override\s+)?(?:readonly\s+)?(?:partial\s+)?(?:class|interface|record|struct|enum)\b)",
        RegexOptions.Compiled | RegexOptions.Multiline)]
    private static partial Regex TypeDeclarationSplit();

    [GeneratedRegex(
        @"\n(?=[ \t]*(?:public|private|protected|internal)\s+(?:static\s+)?(?:async\s+)?(?:[\w:.<>,\[\]\s]+\s+)?\w+\s*\()",
        RegexOptions.Compiled | RegexOptions.Multiline)]
    private static partial Regex MemberDeclarationSplit();

    public IReadOnlyList<string> Chunk(string source, ChunkingStrategy strategy, int lengthMin, int lengthMax)
    {
        if (string.IsNullOrWhiteSpace(source))
        {
            return Array.Empty<string>();
        }

        return strategy switch
        {
            ChunkingStrategy.ByStructure => ChunkByStructure(source),
            ChunkingStrategy.ByMaxLength => ChunkByLength(source, lengthMin, lengthMax),
            _ => ChunkByLength(source, lengthMin, lengthMax)
        };
    }

    private static IReadOnlyList<string> ChunkByStructure(string source)
    {
        var normalized = source.ReplaceLineEndings("\n");

        var typeSplit = TypeDeclarationSplit().Split(normalized);
        var pieces = new List<string>();

        foreach (var segment in typeSplit)
        {
            if (string.IsNullOrWhiteSpace(segment))
            {
                continue;
            }

            var memberSplit = MemberDeclarationSplit().Split(segment);
            foreach (var part in memberSplit)
            {
                var trimmed = part.Trim();
                if (trimmed.Length > 0)
                {
                    pieces.Add(trimmed);
                }
            }
        }

        if (pieces.Count == 0)
        {
            return new[] { normalized.Trim() };
        }

        return pieces;
    }

    private static IReadOnlyList<string> ChunkByLength(string source, int lengthMin, int lengthMax)
    {
        if (lengthMax <= 0)
        {
            return new[] { source };
        }

        lengthMin = Math.Clamp(lengthMin, 1, lengthMax);
        lengthMax = Math.Max(lengthMax, lengthMin);

        var result = new List<string>();
        var remaining = source.AsSpan();

        while (remaining.Length > 0)
        {
            if (remaining.Length <= lengthMax)
            {
                result.Add(remaining.ToString());
                break;
            }

            var window = remaining[..lengthMax];
            var cut = window.LastIndexOf('\n');
            if (cut < lengthMin / 2)
            {
                cut = lengthMax;
            }

            var chunkText = remaining[..cut].ToString().TrimEnd('\r', '\n');
            if (chunkText.Length == 0)
            {
                remaining = remaining[Math.Min(cut + 1, remaining.Length)..];
                continue;
            }

            result.Add(chunkText);
            remaining = remaining[Math.Min(cut + 1, remaining.Length)..];
        }

        return result;
    }
}
