using ProvaThesis.API.Models.Enums;
using ProvaThesis.API.Services.Abstractions;

namespace ProvaThesis.API.Services;

public sealed class FileClassificationService : IFileClassificationService
{
    private static readonly string[] ModuleSuffixes =
    [
        "Controller",
        "Repository",
        "Service",
        "Entity",
        "DTO",
        "Dto"
    ];

    public (CodeFileCategory Category, string FileTypeLabel, string ModuleName) Classify(string relativePath)
    {
        var fileName = Path.GetFileNameWithoutExtension(relativePath);
        var lower = fileName.ToLowerInvariant();
        var pathLower = relativePath.Replace('\\', '/').ToLowerInvariant();

        var category = ClassifyCore(lower, pathLower);
        var label = category.ToString();
        var module = DeriveModuleName(fileName);
        return (category, label, module);
    }

    private static CodeFileCategory ClassifyCore(string fileNameLower, string pathLower)
    {
        if (fileNameLower.EndsWith("controller", StringComparison.Ordinal))
        {
            return CodeFileCategory.Controller;
        }

        if (fileNameLower.EndsWith("repository", StringComparison.Ordinal))
        {
            return CodeFileCategory.Repository;
        }

        if (fileNameLower.EndsWith("service", StringComparison.Ordinal))
        {
            return CodeFileCategory.Service;
        }

        if (fileNameLower.EndsWith("dto", StringComparison.Ordinal)
            || fileNameLower.EndsWith("request", StringComparison.Ordinal)
            || fileNameLower.EndsWith("response", StringComparison.Ordinal))
        {
            return CodeFileCategory.Dto;
        }

        if (fileNameLower.EndsWith("entity", StringComparison.Ordinal)
            || pathLower.Contains("/entities/", StringComparison.Ordinal)
            || pathLower.Contains("\\entities\\", StringComparison.Ordinal))
        {
            return CodeFileCategory.Entity;
        }

        return CodeFileCategory.Other;
    }

    private static string DeriveModuleName(string fileNameWithoutExtension)
    {
        var name = fileNameWithoutExtension;
        foreach (var suffix in ModuleSuffixes)
        {
            if (name.EndsWith(suffix, StringComparison.Ordinal) && name.Length > suffix.Length)
            {
                return name[..^suffix.Length];
            }
        }

        return name;
    }
}
