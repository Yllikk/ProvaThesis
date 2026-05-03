using System.Text;
using System.Text.Json;
using Microsoft.Extensions.Options;
using ProvaThesis.API.Models.Reviews;
using ProvaThesis.API.Options;
using ProvaThesis.API.Services.Abstractions;

namespace ProvaThesis.API.Services;

public sealed class ReviewStorageService(
    IWebHostEnvironment environment,
    IOptions<ProjectStorageOptions> storageOptions,
    ILogger<ReviewStorageService> logger) : IReviewStorageService
{
    private readonly JsonSerializerOptions _jsonOptions = new()
    {
        WriteIndented = true
    };

    public async Task SaveModuleReviewAsync(string projectName, ModuleReview review, CancellationToken cancellationToken = default)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(projectName);
        ArgumentNullException.ThrowIfNull(review);

        var projectDir = EnsureProjectReviewDir(projectName);
        var fileName = $"{SanitizeFileNameToken(review.ModuleName)}.json";
        var path = Path.Combine(projectDir, fileName);

        var json = JsonSerializer.Serialize(review, _jsonOptions);
        await File.WriteAllTextAsync(path, json, new UTF8Encoding(encoderShouldEmitUTF8Identifier: false), cancellationToken);
        logger.LogInformation("Saved module review to {Path}", path);
    }

    public async Task SaveFinalReviewAsync(string projectName, ProjectFinalReview finalReview, CancellationToken cancellationToken = default)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(projectName);
        ArgumentNullException.ThrowIfNull(finalReview);

        var projectDir = EnsureProjectReviewDir(projectName);
        var path = Path.Combine(projectDir, "final_review.json");
        var json = JsonSerializer.Serialize(finalReview, _jsonOptions);
        await File.WriteAllTextAsync(path, json, new UTF8Encoding(encoderShouldEmitUTF8Identifier: false), cancellationToken);
        logger.LogInformation("Saved final review to {Path}", path);
    }

    private string EnsureProjectReviewDir(string projectName)
    {
        var options = storageOptions.Value;
        var storageRoot = Path.GetFullPath(Path.Combine(environment.ContentRootPath, options.RootPath));
        var reviewsDir = Path.Combine(storageRoot, "Reviews", projectName);
        Directory.CreateDirectory(reviewsDir);
        return reviewsDir;
    }

    private static string SanitizeFileNameToken(string value)
    {
        if (string.IsNullOrWhiteSpace(value))
        {
            return "Unknown";
        }

        var chars = Path.GetInvalidFileNameChars();
        var sb = new StringBuilder(value.Length);
        foreach (var ch in value.Trim())
        {
            sb.Append(chars.Contains(ch) ? '_' : ch);
        }

        var s = sb.ToString();
        return string.IsNullOrWhiteSpace(s) ? "Unknown" : s;
    }
}

