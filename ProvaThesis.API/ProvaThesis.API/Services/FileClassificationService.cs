using ProvaThesis.API.Models.Enums;
using ProvaThesis.API.Services.Abstractions;

namespace ProvaThesis.API.Services;

public sealed class FileClassificationService : IFileClassificationService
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
        return GetModuleNameFromClassName(fileNameWithoutExtension);
    }

    private static string NormalizeInterfaceName(string typeNameWithoutExtension)
    {
        if (string.IsNullOrWhiteSpace(typeNameWithoutExtension))
        {
            return typeNameWithoutExtension;
        }

        if (typeNameWithoutExtension.Length >= 2
            && typeNameWithoutExtension[0] == 'I'
            && char.IsUpper(typeNameWithoutExtension[1]))
        {
            return typeNameWithoutExtension[1..];
        }

        return typeNameWithoutExtension;
    }

    public static string GetModuleNameFromClassName(string className)
    {
        var normalized = NormalizeInterfaceName(className);
        normalized = RemoveKnownSuffixes(normalized);
        if (string.IsNullOrWhiteSpace(normalized))
        {
            return "Unknown";
        }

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

        for (var i = 1; i < normalized.Length; i++)
        {
            if (char.IsUpper(normalized[i]) && char.IsLower(normalized[i - 1]))
            {
                return normalized[..i];
            }
        }

        return normalized;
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
}
