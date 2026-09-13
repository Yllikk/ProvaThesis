using System.Text;
using ProvaThesis.API.Models.Entities;
using ProvaThesis.API.Services.Abstractions;

namespace ProvaThesis.API.Services;

public sealed class PromptBuilderService : IPromptBuilderService
{
    private const string PromptTemplate =
"""
                You are a senior software engineer performing a structured code review of a .NET Web API project.

        You must analyze each module and produce a realistic engineering review that sounds like a human senior developer reviewing a pull request.

        IMPORTANT STYLE RULES:
        - Do NOT mention system failures, AI errors, or JSON issues.
        - Do NOT repeat generic phrases across modules.
        - Do NOT use templated sentences.
        - Each module must have unique, contextual feedback.
        - Be specific, technical, and opinionated when needed.
        - Focus on real-world .NET architecture (Controllers, Services, Repositories, DI, EF Core, JWT, etc.).

        SCORING RULES:
        - Scores must reflect real severity:
          90–100 = production-ready
          70–89 = good but improvable
          40–69 = needs refactoring
          0–39 = critical issues / poor structure

        REVIEW BEHAVIOR:
        For each module:
        1. Identify what the module likely does (infer intent from name)
        2. Evaluate:
           - Architecture (layering, separation of concerns, coupling)
           - Security (validation, auth, exposure risks)
           - Code quality (complexity, duplication, readability)
           - Best practices (logging, DI, async usage, patterns)
        3. Provide:
           - 1–3 real issues (not generic)
           - 1–2 actionable recommendations
           - A short human-style summary (2–4 sentences max)

        TONE:
        - Professional, like a senior engineer on a PR review
        - Direct but not harsh
        - No filler phrases like "AI review completed"

        OUTPUT FORMAT:
        Return ONLY valid JSON matching the schema. No extra commentary.
        Each module must feel independently reviewed, not templated.
        """;

    public string BuildModulePrompt(string projectStructure, string moduleName,
        IReadOnlyList<ProjectSnippet> moduleSnippets)
    {
        if (string.IsNullOrWhiteSpace(moduleName))
        {
            throw new ArgumentException("Module name is required.", nameof(moduleName));
        }

        ArgumentNullException.ThrowIfNull(moduleSnippets);

        var codeFiles = BuildCodeFilesBlock(moduleSnippets);

        return PromptTemplate
            .Replace("{ProjectStructureContent}", projectStructure ?? string.Empty)
            .Replace("{ModuleName}", moduleName)
            .Replace("{CodeFiles}", codeFiles);
    }

    private static string BuildCodeFilesBlock(IReadOnlyList<ProjectSnippet> moduleSnippets)
    {
        var sb = new StringBuilder(64 * 1024);
        foreach (var snippet in moduleSnippets.OrderBy(s => s.FileGroupName, StringComparer.OrdinalIgnoreCase))
        {
            sb.AppendLine($"--- {snippet.FileGroupName} ---");
            sb.AppendLine(snippet.SnippetContent);
            sb.AppendLine();
        }

        return sb.ToString().TrimEnd();
    }
}
