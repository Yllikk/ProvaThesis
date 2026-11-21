using System.Text;
using ProvaThesis.API.Models.Entities;
using ProvaThesis.API.Services.Abstractions;

namespace ProvaThesis.API.Services;

public sealed class PromptBuilderService : IPromptBuilderService
{
    private const string PromptTemplate =
"""
You are a senior software engineer performing a structured code review of a .NET Web API project.

Analyze the supplied project context and source code for the single module identified below.
The source code is the primary evidence. Do not invent files, behavior, or defects that are not
supported by the supplied code.

PROJECT STRUCTURE:
{ProjectStructureContent}

MODULE NAME: {ModuleName}

SOURCE FILES FOR THIS MODULE:
{CodeFiles}

REVIEW RULES:
- Give specific, contextual feedback based on the source code.
- Evaluate architecture, security, code quality, and best practices.
- Consider .NET layering, separation of concerns, coupling, validation, authentication,
  authorization, secrets, EF Core usage, dependency injection, logging, async usage,
  error handling, and maintainability where relevant.
- Include 1–3 concrete issues only when supported by the code.
- Include 1–2 actionable recommendations.
- If the module is a DTO, model, or otherwise too small to assess meaningfully, set
  isAnalyzable to false and explain why.
- Do not mention AI, prompts, JSON, system failures, or missing context in the review text.
- Do not use generic filler or repeat identical wording across modules.

SCORING:
- Each category score is an integer from 0 to 25.
- overallRating must equal architectureScore + securityScore + codeQualityScore + bestPracticesScore.
- 90–100 means production-ready; 70–89 good but improvable; 40–69 needs refactoring;
  0–39 critical issues.
- structureRating is an integer from 0 to 100 representing structural quality.

RETURN ONLY ONE VALID JSON OBJECT matching this exact shape:
{
  "moduleName": "{ModuleName}",
  "isAnalyzable": true,
  "notAnalyzableReason": "",
  "architectureDeductions": [],
  "securityDeductions": [],
  "codeQualityDeductions": [],
  "bestPracticesDeductions": [],
  "architectureScore": 0,
  "securityScore": 0,
  "codeQualityScore": 0,
  "bestPracticesScore": 0,
  "goodPractices": [],
  "badPractices": [],
  "recommendations": [],
  "architectureAnalysis": {
    "layering": "",
    "separationOfConcerns": "",
    "coupling": ""
  },
  "securityIssues": [],
  "performanceIssues": [],
  "structureRating": 0,
  "overallRating": 0,
  "summary": ""
}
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
