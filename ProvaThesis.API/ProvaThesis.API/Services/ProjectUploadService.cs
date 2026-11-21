using System.Text;
using ProvaThesis.API.Models.Entities;
using ProvaThesis.API.Repositories;
using ProvaThesis.API.Services.Abstractions;

namespace ProvaThesis.API.Services;

public sealed class ProjectUploadService(
    IArchiveExtractionService archiveExtraction,
    IClassSnippetExtractor classExtractor,
    IProjectRepository projects,
    ILogger<ProjectUploadService> logger) : IProjectUploadService
{
    private static readonly HashSet<string> IgnoredPathSegments = new(StringComparer.OrdinalIgnoreCase)
    {
        "bin",
        "obj",
        "node_modules",
        ".git",
        ".vs"
    };

    private static readonly HashSet<string> AllowedExtensions = new(StringComparer.OrdinalIgnoreCase)
    {
        ".cs",
        ".java",
        ".ts"
    };

    public async Task<Project> UploadAndProcessAsync(
        IFormFile archive,
        int userId,
        string? description = null,
        string? projectNameOverride = null,
        string? languageOverride = null,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(archive);
        if (archive.Length == 0)
        {
            throw new ArgumentException("Archive is empty.", nameof(archive));
        }

        var ext = Path.GetExtension(archive.FileName);
        if (!string.Equals(ext, ".zip", StringComparison.OrdinalIgnoreCase)
            && !string.Equals(ext, ".rar", StringComparison.OrdinalIgnoreCase))
        {
            throw new ArgumentException("Only .zip and .rar archives are supported.", nameof(archive));
        }

        var projectName = string.IsNullOrWhiteSpace(projectNameOverride)
            ? GetProjectName(archive)
            : projectNameOverride.Trim();
        var tempDir = Path.Combine(Path.GetTempPath(), "ProvaThesis", Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(tempDir);

        try
        {
            var archivePath = Path.Combine(tempDir, $"__upload{ext}");
            logger.LogInformation("Extracting archive for project {ProjectName} in temp dir {Path}", projectName, tempDir);

            await using (var output = new FileStream(archivePath, FileMode.Create, FileAccess.Write, FileShare.None,
                           bufferSize: 1 << 16, useAsync: true))
            {
                await archive.CopyToAsync(output, cancellationToken);
            }

            await archiveExtraction.ExtractAsync(archivePath, tempDir, cancellationToken);

            var now = DateTime.UtcNow;
            var project = new Project
            {
                UserId = userId,
                ProjectName = projectName,
                Description = string.IsNullOrWhiteSpace(description) ? null : description.Trim(),
                Language = null,
                Status = "Uploaded",
                CreatedAt = now,
                LastAnalyzedAt = null
            };

            var extensionCounts = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase);


            foreach (var filePath in Directory.EnumerateFiles(tempDir, "*.*", SearchOption.AllDirectories))
            {
                cancellationToken.ThrowIfCancellationRequested();

                var relativeToExtracted = Path.GetRelativePath(tempDir, filePath);
                if (IsIgnoredPath(relativeToExtracted))
                {
                    continue;
                }

                var extension = Path.GetExtension(filePath);
                if (!AllowedExtensions.Contains(extension))
                {
                    continue;
                }

                extensionCounts.TryGetValue(extension, out var count);
                extensionCounts[extension] = count + 1;

                string text;
                try
                {
                    text = await File.ReadAllTextAsync(filePath, cancellationToken);
                }
                catch (Exception ex)
                {
                    logger.LogWarning(ex, "Skipping unreadable file {File}", relativeToExtracted);
                    continue;
                }

                var extracted = classExtractor.Extract(text, extension);
                if (extracted.Count == 0)
                {
                    var fallbackClass = Path.GetFileNameWithoutExtension(filePath);
                    extracted =
                    [
                        new ExtractedClassSnippet(
                            fallbackClass,
                            ClassSnippetExtractor.DeriveModuleFromClassName(fallbackClass),
                            text)
                    ];
                }

                foreach (var snippet in extracted)
                {
                    project.Snippets.Add(new ProjectSnippet
                    {
                        ModuleName = snippet.ModuleName,
                        FileGroupName = snippet.ClassName,
                        SnippetContent = snippet.Source,
                        CreatedAt = now
                    });
                }
            }

            project.Language = string.IsNullOrWhiteSpace(languageOverride)
                ? DetectLanguage(extensionCounts)
                : languageOverride.Trim();

            await projects.AddAsync(project, cancellationToken);
            await projects.SaveChangesAsync(cancellationToken);

            logger.LogInformation("Saved project {ProjectId} with {SnippetCount} snippets to database",
                project.Id, project.Snippets.Count);

            return project;
        }
        finally
        {
            try
            {
                if (Directory.Exists(tempDir))
                {
                    Directory.Delete(tempDir, recursive: true);
                }
            }
            catch (Exception ex)
            {
                logger.LogWarning(ex, "Failed to delete temp directory {Path}", tempDir);
            }
        }
    }

    public static string BuildProjectStructureFromSnippets(string projectName,
        IEnumerable<ProjectSnippet> snippets)
    {
        var sb = new StringBuilder(4 * 1024);
        sb.AppendLine($"{projectName}/");

        foreach (var moduleGroup in snippets
                     .GroupBy(s => s.ModuleName, StringComparer.OrdinalIgnoreCase)
                     .OrderBy(g => g.Key, StringComparer.OrdinalIgnoreCase))
        {
            sb.AppendLine($"  {moduleGroup.Key}/");
            foreach (var snippet in moduleGroup.OrderBy(s => s.FileGroupName, StringComparer.OrdinalIgnoreCase))
            {
                sb.AppendLine($"    {snippet.FileGroupName}");
            }
        }

        return sb.ToString().TrimEnd();
    }

    public static string GenerateProjectStructureTree(string extractedRoot)
    {
        if (string.IsNullOrWhiteSpace(extractedRoot) || !Directory.Exists(extractedRoot))
        {
            return string.Empty;
        }

        var sb = new StringBuilder(16 * 1024);
        WriteDirectoryTree(sb, extractedRoot, indent: "", isLast: true);
        return sb.ToString().TrimEnd();
    }

    private static bool IsIgnoredPath(string relativePath)
    {
        var segments = relativePath.Split(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar);
        return segments.Any(IgnoredPathSegments.Contains);
    }

    private static string GetProjectName(IFormFile archive)
    {
        var name = Path.GetFileNameWithoutExtension(archive.FileName);
        return string.IsNullOrWhiteSpace(name) ? "Untitled" : name;
    }

    private static string? DetectLanguage(IReadOnlyDictionary<string, int> extensionCounts)
    {
        if (extensionCounts.Count == 0)
        {
            return null;
        }

        var dominant = extensionCounts.MaxBy(kvp => kvp.Value).Key;
        return dominant.ToLowerInvariant() switch
        {
            ".cs" => "C#",
            ".java" => "Java",
            ".ts" => "TypeScript",
            _ => null
        };
    }

    private static void WriteDirectoryTree(StringBuilder sb, string dir, string indent, bool isLast)
    {
        var dirName = new DirectoryInfo(dir).Name;
        if (string.IsNullOrWhiteSpace(dirName))
        {
            dirName = dir;
        }

        sb.Append(indent);
        sb.Append(isLast ? "└── " : "├── ");
        sb.Append(dirName.Replace('\\', '/'));
        sb.AppendLine("/");

        var childIndent = indent + (isLast ? "    " : "│   ");

        var entries = new List<(string Path, bool IsDir)>();
        try
        {
            foreach (var d in Directory.EnumerateDirectories(dir))
            {
                var name = Path.GetFileName(d);
                if (!string.IsNullOrWhiteSpace(name) && IgnoredPathSegments.Contains(name))
                {
                    continue;
                }

                entries.Add((d, true));
            }

            foreach (var f in Directory.EnumerateFiles(dir))
            {
                var fileName = Path.GetFileName(f);
                if (string.Equals(fileName, "__upload.zip", StringComparison.OrdinalIgnoreCase)
                    || string.Equals(fileName, "__upload.rar", StringComparison.OrdinalIgnoreCase))
                {
                    continue;
                }

                entries.Add((f, false));
            }
        }
        catch
        {
            return;
        }

        entries = entries
            .OrderByDescending(e => e.IsDir)
            .ThenBy(e => Path.GetFileName(e.Path), StringComparer.OrdinalIgnoreCase)
            .ToList();

        for (var i = 0; i < entries.Count; i++)
        {
            var (path, isDir) = entries[i];
            var lastChild = i == entries.Count - 1;
            if (isDir)
            {
                WriteDirectoryTree(sb, path, childIndent, lastChild);
                continue;
            }

            sb.Append(childIndent);
            sb.Append(lastChild ? "└── " : "├── ");
            sb.AppendLine(Path.GetFileName(path));
        }
    }

}
