using System.Text;
using System.Text.Json;
using ProvaThesis.API.Models.Reviews;
using ProvaThesis.API.Repositories;
using ProvaThesis.API.Services.Abstractions;

namespace ProvaThesis.API.Services;

public sealed class ProjectReviewService(
    IProjectRepository projects,
    IPromptBuilderService promptBuilder,
    IAiReviewService aiReview,
    ILogger<ProjectReviewService> logger) : IProjectReviewService
{
    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        PropertyNameCaseInsensitive = true
    };

    private static readonly JsonSerializerOptions SerializeOptions = new()
    {
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase
    };

    public async Task<ProjectFinalReview> ReviewProjectAsync(string projectName, CancellationToken cancellationToken = default)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(projectName);

        var project = await projects.GetByProjectNameAsync(projectName, cancellationToken);
        if (project is null)
        {
            throw new KeyNotFoundException($"Project not found: {projectName}");
        }

        return await ReviewLoadedProjectAsync(project, cancellationToken);
    }

    public async Task<ProjectFinalReview> ReviewProjectByIdAsync(int projectId, int userId,
        CancellationToken cancellationToken = default)
    {
        var project = await projects.GetByIdForUserAsync(projectId, userId, cancellationToken);
        if (project is null)
        {
            throw new KeyNotFoundException($"Project not found: {projectId}");
        }

        return await ReviewLoadedProjectAsync(project, cancellationToken);
    }

    private async Task<ProjectFinalReview> ReviewLoadedProjectAsync(Models.Entities.Project project,
        CancellationToken cancellationToken)
    {
        var projectName = project.ProjectName;
        var snippets = await projects.GetSnippetsByProjectIdAsync(project.Id, cancellationToken);
        if (snippets.Count == 0)
        {
            throw new InvalidOperationException($"Project {projectName} has no snippets to analyze.");
        }

        var projectStructure = ProjectUploadService.BuildProjectStructureFromSnippets(project.ProjectName, snippets);
        var moduleGroups = snippets
            .GroupBy(s => s.ModuleName, StringComparer.OrdinalIgnoreCase)
            .OrderBy(g => g.Key, StringComparer.OrdinalIgnoreCase)
            .ToList();

        logger.LogInformation("Modules found for project {ProjectName}: {Modules}",
            projectName, string.Join(", ", moduleGroups.Select(g => g.Key)));

        var reviews = new List<ModuleReview>();

        foreach (var moduleGroup in moduleGroups)
        {
            cancellationToken.ThrowIfCancellationRequested();

            var moduleName = moduleGroup.Key;
            if (string.IsNullOrWhiteSpace(moduleName))
            {
                continue;
            }

            var moduleSnippets = moduleGroup.ToList();

            try
            {
                logger.LogInformation("Module {ModuleName}: {SnippetCount} snippets.", moduleName, moduleSnippets.Count);

                var prompt = promptBuilder.BuildModulePrompt(projectStructure, moduleName, moduleSnippets);
                var aiJson = await aiReview.ReviewModuleAsync(prompt, cancellationToken);

                if (!TryParseModuleReview(aiJson, moduleName, out var review))
                {
                    logger.LogWarning("Invalid AI JSON for module {ModuleName}. Applying rule-based fallback engine and continuing.", moduleName);
                    review = BuildRuleBasedFallbackReview(moduleName, moduleSnippets, "Invalid AI JSON response (see logs).");
                }

                reviews.Add(review);
                logger.LogInformation("AI review succeeded for module {ModuleName}.", moduleName);
            }
            catch (Exception ex)
            {
                logger.LogError(ex, "Failed to review module {ModuleName}. Saving controlled error review and continuing.", moduleName);
                reviews.Add(BuildRuleBasedFallbackReview(moduleName, moduleSnippets, ex.Message));
            }
        }

        var overallScore = reviews.Count == 0 ? 0 : (int)Math.Round(reviews.Average(r => ClampRating(r.OverallRating)));

        var finalReview = new ProjectFinalReview
        {
            ProjectName = projectName,
            OverallScore = ClampRating(overallScore),
            Modules = reviews
        };

        var analysisJson = JsonSerializer.Serialize(finalReview, SerializeOptions);
        var analyzedAt = DateTime.UtcNow;
        await projects.SaveAnalysisAsync(project.Id, finalReview.OverallScore, analysisJson, analyzedAt, cancellationToken);

        logger.LogInformation("Saved analysis for project {ProjectName} with overall score {OverallScore}",
            projectName, finalReview.OverallScore);

        return finalReview;
    }

    private static bool TryParseModuleReview(string aiJson, string fallbackModuleName, out ModuleReview review)
    {
        review = new ModuleReview { ModuleName = fallbackModuleName };

        if (string.IsNullOrWhiteSpace(aiJson))
        {
            return false;
        }

        try
        {
            using var doc = JsonDocument.Parse(aiJson);
            if (doc.RootElement.ValueKind != JsonValueKind.Object)
            {
                return false;
            }
        }
        catch
        {
            return false;
        }

        try
        {
            var parsed = JsonSerializer.Deserialize<ModuleReview>(aiJson, JsonOptions);
            if (parsed is null)
            {
                return false;
            }

            if (string.IsNullOrWhiteSpace(parsed.ModuleName))
            {
                parsed.ModuleName = fallbackModuleName;
            }

            if (!HasValidAiScoringPayload(parsed))
            {
                return false;
            }

            NormalizeModuleReview(parsed, parsed.ModuleName, isFailureFallback: false);

            review = parsed;
            return true;
        }
        catch
        {
            return false;
        }
    }

    private static int ClampRating(int value) => Math.Clamp(value, 0, 100);
    private static int ClampSubScore(int value) => Math.Clamp(value, 0, 25);
    private static int ClampMinimumNonFailureScore(int value) => Math.Clamp(value, 5, 25);

    private static int ComputeCategoryScoreFromDeductions(IEnumerable<string>? deductionCodes)
    {
        if (deductionCodes is null)
        {
            return 0;
        }

        var uniqueCount = new HashSet<string>(deductionCodes.Where(s => !string.IsNullOrWhiteSpace(s)),
            StringComparer.OrdinalIgnoreCase).Count;
        return uniqueCount * 5;
    }

    private static void NormalizeModuleReview(ModuleReview review, string fallbackModuleName, bool isFailureFallback)
    {
        review.ModuleName = string.IsNullOrWhiteSpace(review.ModuleName) ? fallbackModuleName : review.ModuleName;
        review.Summary ??= "";
        review.NotAnalyzableReason ??= "";

        review.GoodPractices ??= [];
        review.BadPractices ??= [];
        review.Recommendations ??= [];
        review.SecurityIssues ??= [];
        review.PerformanceIssues ??= [];
        review.ArchitectureAnalysis ??= new ArchitectureAnalysis();

        review.ArchitectureDeductions ??= [];
        review.SecurityDeductions ??= [];
        review.CodeQualityDeductions ??= [];
        review.BestPracticesDeductions ??= [];

        if (!review.IsAnalyzable)
        {
            review.ArchitectureScore = 0;
            review.SecurityScore = 0;
            review.CodeQualityScore = 0;
            review.BestPracticesScore = 0;
            review.OverallRating = 0;
            review.StructureRating = 0;
            if (string.IsNullOrWhiteSpace(review.NotAnalyzableReason))
            {
                review.NotAnalyzableReason = "Module marked as not analyzable (DTO-only/empty).";
            }

            if (string.IsNullOrWhiteSpace(review.Summary))
            {
                review.Summary = $"Not analyzable: {review.NotAnalyzableReason}";
            }

            return;
        }

        var hasAllAiScores =
            review.ArchitectureScore.HasValue &&
            review.SecurityScore.HasValue &&
            review.CodeQualityScore.HasValue &&
            review.BestPracticesScore.HasValue;

        int arch;
        int sec;
        int qual;
        int bp;

        if (hasAllAiScores)
        {
            arch = ClampSubScore(review.ArchitectureScore ?? 0);
            sec = ClampSubScore(review.SecurityScore ?? 0);
            qual = ClampSubScore(review.CodeQualityScore ?? 0);
            bp = ClampSubScore(review.BestPracticesScore ?? 0);
        }
        else
        {
            var hasAnyDeductions =
                review.ArchitectureDeductions.Count > 0 ||
                review.SecurityDeductions.Count > 0 ||
                review.CodeQualityDeductions.Count > 0 ||
                review.BestPracticesDeductions.Count > 0;

            if (hasAnyDeductions)
            {
                arch = ClampSubScore(25 - ComputeCategoryScoreFromDeductions(review.ArchitectureDeductions));
                sec = ClampSubScore(25 - ComputeCategoryScoreFromDeductions(review.SecurityDeductions));
                qual = ClampSubScore(25 - ComputeCategoryScoreFromDeductions(review.CodeQualityDeductions));
                bp = ClampSubScore(25 - ComputeCategoryScoreFromDeductions(review.BestPracticesDeductions));
            }
            else
            {
                arch = 5;
                sec = 5;
                qual = 5;
                bp = 5;
                if (string.IsNullOrWhiteSpace(review.Summary))
                {
                    review.Summary = "Incomplete AI review output detected; conservative defaults applied.";
                }
            }
        }

        if (!isFailureFallback)
        {
            arch = ClampMinimumNonFailureScore(arch);
            sec = ClampMinimumNonFailureScore(sec);
            qual = ClampMinimumNonFailureScore(qual);
            bp = ClampMinimumNonFailureScore(bp);
        }
        else
        {
            arch = Math.Clamp(arch, 5, 10);
            sec = Math.Clamp(sec, 5, 10);
            qual = Math.Clamp(qual, 5, 10);
            bp = Math.Clamp(bp, 5, 10);
        }

        review.ArchitectureScore = ClampSubScore(arch);
        review.SecurityScore = ClampSubScore(sec);
        review.CodeQualityScore = ClampSubScore(qual);
        review.BestPracticesScore = ClampSubScore(bp);

        review.OverallRating = ClampRating(
            (review.ArchitectureScore ?? 0) +
            (review.SecurityScore ?? 0) +
            (review.CodeQualityScore ?? 0) +
            (review.BestPracticesScore ?? 0));
        review.StructureRating = ClampRating(2 * ((review.ArchitectureScore ?? 0) + (review.CodeQualityScore ?? 0)));

        if (string.IsNullOrWhiteSpace(review.Summary))
        {
            review.Summary = "Hybrid review completed.";
        }
    }

    private static bool HasValidAiScoringPayload(ModuleReview r)
    {
        var hasAllScores =
            r.ArchitectureScore.HasValue &&
            r.SecurityScore.HasValue &&
            r.CodeQualityScore.HasValue &&
            r.BestPracticesScore.HasValue;
        if (hasAllScores)
        {
            return true;
        }

        return r.ArchitectureDeductions.Count > 0 ||
               r.SecurityDeductions.Count > 0 ||
               r.CodeQualityDeductions.Count > 0 ||
               r.BestPracticesDeductions.Count > 0 ||
               !r.IsAnalyzable;
    }

    private static ModuleReview BuildRuleBasedFallbackReview(string moduleName,
        IReadOnlyList<Models.Entities.ProjectSnippet> moduleSnippets, string errorMessage)
    {
        var combinedText = string.Join('\n', moduleSnippets.Select(s => s.SnippetContent));
        var (arch, sec, qual, bp, notes) = ScoreModuleByHeuristics(combinedText);

        var review = new ModuleReview
        {
            ModuleName = moduleName,
            IsAnalyzable = true,
            NotAnalyzableReason = "",
            ArchitectureDeductions = [],
            SecurityDeductions = [],
            CodeQualityDeductions = [],
            BestPracticesDeductions = [],
            ArchitectureScore = arch,
            SecurityScore = sec,
            CodeQualityScore = qual,
            BestPracticesScore = bp,
            GoodPractices = [],
            BadPractices = [],
            Recommendations = ["AI review failed or returned invalid JSON. Please retry or inspect logs."],
            ArchitectureAnalysis = new ArchitectureAnalysis
            {
                Layering = "",
                SeparationOfConcerns = "",
                Coupling = ""
            },
            SecurityIssues = [],
            PerformanceIssues = [],
            StructureRating = 0,
            OverallRating = 0,
            Summary =
                $"Rule-based evaluation applied due to AI failure. {notes}".Trim()
        };
        if (!string.IsNullOrWhiteSpace(errorMessage))
        {
            review.BadPractices.Add($"AI failure: {errorMessage}");
        }

        NormalizeModuleReview(review, moduleName, isFailureFallback: true);
        return review;
    }

    private static (int arch, int sec, int qual, int bp, string notes) ScoreModuleByHeuristics(string text)
    {
        var arch = 0;
        var sec = 0;
        var qual = 0;
        var bp = 0;

        var notes = new List<string>();

        if (text.Contains("Controller", StringComparison.OrdinalIgnoreCase) ||
            text.Contains("Service", StringComparison.OrdinalIgnoreCase) ||
            text.Contains("Repository", StringComparison.OrdinalIgnoreCase))
        {
            arch += 10;
            notes.Add("Detected typical layering keywords (controller/service/repository).");
        }

        if (!(text.Contains("Service", StringComparison.OrdinalIgnoreCase) || text.Contains("Repository", StringComparison.OrdinalIgnoreCase)) &&
            text.Contains("Controller", StringComparison.OrdinalIgnoreCase))
        {
            arch -= 10;
            notes.Add("Controllers without services/repositories suggests weak layering.");
        }

        if (text.Count(c => c == '\n') > 1200)
        {
            arch -= 10;
            notes.Add("Very large module snippet suggests god-class risk.");
        }

        if (text.Contains("ApiKey", StringComparison.OrdinalIgnoreCase) ||
            text.Contains("Password", StringComparison.OrdinalIgnoreCase) ||
            text.Contains("Bearer ", StringComparison.OrdinalIgnoreCase) ||
            text.Contains("secret", StringComparison.OrdinalIgnoreCase))
        {
            sec -= 10;
            notes.Add("Potential hardcoded secret/auth token patterns detected.");
        }

        if (!(text.Contains("ModelState", StringComparison.OrdinalIgnoreCase) ||
              text.Contains("[Required]", StringComparison.OrdinalIgnoreCase) ||
              text.Contains("TryParse", StringComparison.OrdinalIgnoreCase) ||
              text.Contains("Validate", StringComparison.OrdinalIgnoreCase)))
        {
            sec -= 10;
            notes.Add("No obvious validation patterns detected.");
        }

        if (text.Contains("public async Task", StringComparison.OrdinalIgnoreCase) && text.Count(c => c == '\n') > 800)
        {
            qual -= 10;
            notes.Add("Large async surface suggests long-method risk.");
        }

        if (System.Text.RegularExpressions.Regex.IsMatch(text, @"\b\d{2,}\b"))
        {
            qual -= 10;
            notes.Add("Magic-number patterns detected.");
        }

        if (!(text.Contains("IServiceCollection", StringComparison.OrdinalIgnoreCase) ||
              System.Text.RegularExpressions.Regex.IsMatch(text, @"public\s+\w+\s*\(\s*I\w+")))
        {
            bp -= 10;
            notes.Add("No obvious dependency injection patterns detected.");
        }

        if (!(text.Contains("ILogger", StringComparison.OrdinalIgnoreCase) ||
              text.Contains("LogInformation", StringComparison.OrdinalIgnoreCase) ||
              text.Contains("LogError", StringComparison.OrdinalIgnoreCase)))
        {
            bp -= 10;
            notes.Add("No obvious logging usage detected.");
        }

        arch = ClampSubScore(arch);
        sec = ClampSubScore(sec);
        qual = ClampSubScore(qual);
        bp = ClampSubScore(bp);

        return (arch, sec, qual, bp, string.Join(" ", notes));
    }
}
