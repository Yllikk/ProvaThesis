using System.Text;
using System.Text.Json;
using Microsoft.Extensions.Options;
using ProvaThesis.API.Models.Reviews;
using ProvaThesis.API.Options;
using ProvaThesis.API.Services.Abstractions;

namespace ProvaThesis.API.Services;

public sealed class ProjectReviewService(
    IWebHostEnvironment environment,
    IOptions<ProjectStorageOptions> storageOptions,
    IPromptBuilderService promptBuilder,
    IAiReviewService aiReview,
    IReviewStorageService storage,
    ILogger<ProjectReviewService> logger) : IProjectReviewService
{
    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        PropertyNameCaseInsensitive = true
    };

    public async Task<ProjectFinalReview> ReviewProjectAsync(string projectName, CancellationToken cancellationToken = default)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(projectName);

        var options = storageOptions.Value;
        var storageRoot = Path.GetFullPath(Path.Combine(environment.ContentRootPath, options.RootPath));

        var snippetsProjectPath = Path.Combine(storageRoot, "Snippets", projectName);
        if (!Directory.Exists(snippetsProjectPath))
        {
            throw new DirectoryNotFoundException($"Project snippets folder not found: {snippetsProjectPath}");
        }

        var moduleDirs = Directory.EnumerateDirectories(snippetsProjectPath, "*", SearchOption.TopDirectoryOnly)
            .Where(d => !string.Equals(Path.GetFileName(d), "Structure", StringComparison.OrdinalIgnoreCase))
            .OrderBy(d => Path.GetFileName(d), StringComparer.OrdinalIgnoreCase)
            .ToList();

        logger.LogInformation("Modules found for project {ProjectName}: {Modules}",
            projectName, string.Join(", ", moduleDirs.Select(Path.GetFileName)));

        foreach (var moduleDir in moduleDirs)
        {
            cancellationToken.ThrowIfCancellationRequested();

            var moduleName = Path.GetFileName(moduleDir);
            if (string.IsNullOrWhiteSpace(moduleName))
            {
                continue;
            }

            try
            {
                var snippetFiles = Directory.EnumerateFiles(moduleDir, "*.txt", SearchOption.TopDirectoryOnly).ToList();
                logger.LogInformation("Module {ModuleName}: {FileCount} snippet files.", moduleName, snippetFiles.Count);

                var prompt = promptBuilder.BuildModulePrompt(snippetsProjectPath, moduleName);
                var aiJson = await aiReview.ReviewModuleAsync(prompt, cancellationToken);

                if (!TryParseModuleReview(aiJson, moduleName, out var review))
                {
                    logger.LogWarning("Invalid AI JSON for module {ModuleName}. Applying rule-based fallback engine and continuing.", moduleName);
                    review = BuildRuleBasedFallbackReview(moduleName, moduleDir, "Invalid AI JSON response (see logs).");
                }

                await storage.SaveModuleReviewAsync(projectName, review, cancellationToken);
                logger.LogInformation("AI review succeeded for module {ModuleName}.", moduleName);
            }
            catch (Exception ex)
            {
                logger.LogError(ex, "Failed to review module {ModuleName}. Saving controlled error review and continuing.", moduleName);
                try
                {
                    var review = BuildRuleBasedFallbackReview(moduleName, moduleDir, ex.Message);
                    await storage.SaveModuleReviewAsync(projectName, review, cancellationToken);
                }
                catch (Exception storageEx)
                {
                    logger.LogWarning(storageEx, "Failed to save controlled error review for module {ModuleName}.", moduleName);
                }
            }
        }

        // Final aggregation: read all saved module JSON files (excluding final_review.json)
        var reviewsDir = Path.Combine(storageRoot, "Reviews", projectName);
        var moduleJsonPaths = Directory.Exists(reviewsDir)
            ? Directory.EnumerateFiles(reviewsDir, "*.json", SearchOption.TopDirectoryOnly)
                .Where(p => !string.Equals(Path.GetFileName(p), "final_review.json", StringComparison.OrdinalIgnoreCase))
                .OrderBy(p => Path.GetFileName(p), StringComparer.OrdinalIgnoreCase)
                .ToList()
            : [];

        var reviews = new List<ModuleReview>();
        foreach (var path in moduleJsonPaths)
        {
            cancellationToken.ThrowIfCancellationRequested();
            try
            {
                var json = await File.ReadAllTextAsync(path, cancellationToken);
                var parsed = JsonSerializer.Deserialize<ModuleReview>(json, JsonOptions);
                if (parsed is null)
                {
                    logger.LogWarning("Skipping unreadable module review file {Path}.", path);
                    continue;
                }

                parsed.ModuleName = string.IsNullOrWhiteSpace(parsed.ModuleName)
                    ? Path.GetFileNameWithoutExtension(path)
                    : parsed.ModuleName;

                NormalizeModuleReview(parsed, parsed.ModuleName, isFailureFallback: false);

                reviews.Add(parsed);
            }
            catch (Exception ex)
            {
                logger.LogWarning(ex, "Failed reading module review file {Path}. Skipping.", path);
            }
        }

        var overallScore = reviews.Count == 0 ? 0 : (int)Math.Round(reviews.Average(r => ClampRating(r.OverallRating)));

        var finalReview = new ProjectFinalReview
        {
            ProjectName = projectName,
            OverallScore = ClampRating(overallScore),
            Modules = reviews
        };

        await storage.SaveFinalReviewAsync(projectName, finalReview, cancellationToken);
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

        // Each unique deduction triggers -5, but we DO NOT default to 25 here.
        // Deductions only apply when an AI explicitly provides them and we choose the deduction-based path.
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

        // If not analyzable, allow 0-score output (reserved case).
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

        // 1) If AI provided explicit scores, we apply them directly (after clamping).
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
            // Safe: hasAllAiScores guarantees HasValue.
            arch = ClampSubScore(review.ArchitectureScore ?? 0);
            sec = ClampSubScore(review.SecurityScore ?? 0);
            qual = ClampSubScore(review.CodeQualityScore ?? 0);
            bp = ClampSubScore(review.BestPracticesScore ?? 0);
        }
        else
        {
            // 2) If scores are missing but deductions exist, use deduction-based scoring:
            // start 25 and deduct 5 per unique triggered rule.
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
                // Legacy / incomplete persisted review: never default to perfect.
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

        // For non-failure evaluations, 0 is forbidden. Minimum is 5.
        if (!isFailureFallback)
        {
            arch = ClampMinimumNonFailureScore(arch);
            sec = ClampMinimumNonFailureScore(sec);
            qual = ClampMinimumNonFailureScore(qual);
            bp = ClampMinimumNonFailureScore(bp);
        }
        else
        {
            // Failure fallback: keep in safe 5–10 range if they end up too low.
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

    private static ModuleReview BuildRuleBasedFallbackReview(string moduleName, string moduleDir, string errorMessage)
    {
        var (arch, sec, qual, bp, notes) = ScoreModuleByHeuristics(moduleDir);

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

    private static (int arch, int sec, int qual, int bp, string notes) ScoreModuleByHeuristics(string moduleDir)
    {
        // Start from 0; heuristics add/deduct. Clamp to 0–25.
        var arch = 0;
        var sec = 0;
        var qual = 0;
        var bp = 0;

        var notes = new List<string>();

        var files = Directory.Exists(moduleDir)
            ? Directory.EnumerateFiles(moduleDir, "*.txt", SearchOption.TopDirectoryOnly).ToList()
            : [];

        var content = new StringBuilder();
        foreach (var f in files)
        {
            try { content.AppendLine(File.ReadAllText(f)); }
            catch { /* ignore */ }
        }

        var text = content.ToString();

        // Architecture: detect controllers/services/repos => +10
        if (text.Contains("Controller", StringComparison.OrdinalIgnoreCase) ||
            text.Contains("Service", StringComparison.OrdinalIgnoreCase) ||
            text.Contains("Repository", StringComparison.OrdinalIgnoreCase))
        {
            arch += 10;
            notes.Add("Detected typical layering keywords (controller/service/repository).");
        }

        // Architecture: missing layering heuristic (very rough) => -10
        if (!(text.Contains("Service", StringComparison.OrdinalIgnoreCase) || text.Contains("Repository", StringComparison.OrdinalIgnoreCase)) &&
            text.Contains("Controller", StringComparison.OrdinalIgnoreCase))
        {
            arch -= 10;
            notes.Add("Controllers without services/repositories suggests weak layering.");
        }

        // Architecture: god class heuristic => -10 (very long file)
        if (text.Count(c => c == '\n') > 1200)
        {
            arch -= 10;
            notes.Add("Very large module snippet suggests god-class risk.");
        }

        // Security: hardcoded secrets / suspicious strings => -10
        if (text.Contains("ApiKey", StringComparison.OrdinalIgnoreCase) ||
            text.Contains("Password", StringComparison.OrdinalIgnoreCase) ||
            text.Contains("Bearer ", StringComparison.OrdinalIgnoreCase) ||
            text.Contains("secret", StringComparison.OrdinalIgnoreCase))
        {
            sec -= 10;
            notes.Add("Potential hardcoded secret/auth token patterns detected.");
        }

        // Security: missing validation heuristic => -10 (no ModelState / validation attributes / TryParse checks)
        if (!(text.Contains("ModelState", StringComparison.OrdinalIgnoreCase) ||
              text.Contains("[Required]", StringComparison.OrdinalIgnoreCase) ||
              text.Contains("TryParse", StringComparison.OrdinalIgnoreCase) ||
              text.Contains("Validate", StringComparison.OrdinalIgnoreCase)))
        {
            sec -= 10;
            notes.Add("No obvious validation patterns detected.");
        }

        // Code quality: long methods heuristic => -10
        if (text.Contains("public async Task", StringComparison.OrdinalIgnoreCase) && text.Count(c => c == '\n') > 800)
        {
            qual -= 10;
            notes.Add("Large async surface suggests long-method risk.");
        }

        // Code quality: magic numbers heuristic => -10
        if (System.Text.RegularExpressions.Regex.IsMatch(text, @"\b\d{2,}\b"))
        {
            qual -= 10;
            notes.Add("Magic-number patterns detected.");
        }

        // Best practices: missing DI => -10 (no constructor injection / no IServiceCollection usage)
        if (!(text.Contains("IServiceCollection", StringComparison.OrdinalIgnoreCase) ||
              System.Text.RegularExpressions.Regex.IsMatch(text, @"public\s+\w+\s*\(\s*I\w+")))
        {
            bp -= 10;
            notes.Add("No obvious dependency injection patterns detected.");
        }

        // Best practices: missing logging => -10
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

