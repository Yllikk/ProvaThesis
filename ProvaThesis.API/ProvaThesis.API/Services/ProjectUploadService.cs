using System.Text;
using Microsoft.Extensions.Options;
using ProvaThesis.API.Models.Entities;
using ProvaThesis.API.Models.Enums;
using ProvaThesis.API.Options;
using ProvaThesis.API.Repositories;
using ProvaThesis.API.Services.Abstractions;

namespace ProvaThesis.API.Services;

public sealed class ProjectUploadService(
    IWebHostEnvironment environment,
    IOptions<ProjectStorageOptions> storageOptions,
    IArchiveExtractionService archiveExtraction,
    IFileClassificationService classification,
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

    public async Task<Project> UploadAndProcessAsync(IFormFile archive, ChunkingStrategy chunkingStrategy,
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

        var options = storageOptions.Value;
        var storageRoot = Path.GetFullPath(Path.Combine(environment.ContentRootPath, options.RootPath));
        Directory.CreateDirectory(storageRoot);

        var projectId = Guid.NewGuid();
        var projectName = GetProjectNameOrFallback(projectId, archive);
        var projectFolderName = SanitizePathSegment(projectName);

        var uploadsRoot = Path.Combine(storageRoot, "Uploads");
        var snippetsRoot = Path.Combine(storageRoot, "Snippets");
        Directory.CreateDirectory(uploadsRoot);
        Directory.CreateDirectory(snippetsRoot);

        var uploadDir = CreateUniqueDirectory(Path.Combine(uploadsRoot, projectFolderName));
        var extractedDir = uploadDir;
        var archivePath = Path.Combine(uploadDir, $"__upload{ext}");

        var snippetProjectDir = CreateUniqueDirectory(Path.Combine(snippetsRoot, projectFolderName));

        Directory.CreateDirectory(extractedDir);
        Directory.CreateDirectory(snippetProjectDir);

        logger.LogInformation("Saving archive for project {ProjectId} to {Path}", projectId, archivePath);
        await using (var output = new FileStream(archivePath, FileMode.Create, FileAccess.Write, FileShare.None,
                       bufferSize: 1 << 16, useAsync: true))
        {
            await archive.CopyToAsync(output, cancellationToken);
        }

        await archiveExtraction.ExtractAsync(archivePath, extractedDir, cancellationToken);

        var relativeProjectPath = Path.GetRelativePath(environment.ContentRootPath, uploadDir);
        var project = new Project
        {
            Id = projectId,
            Name = projectName,
            UploadDate = DateTimeOffset.UtcNow,
            OriginalArchiveFileName = archive.FileName,
            RelativeStoragePath = relativeProjectPath,
            ChunkingStrategy = chunkingStrategy
        };

        foreach (var filePath in Directory.EnumerateFiles(extractedDir, "*.*", SearchOption.AllDirectories))
        {
            cancellationToken.ThrowIfCancellationRequested();

            var relativeToExtracted = Path.GetRelativePath(extractedDir, filePath);
            if (IsIgnoredPath(relativeToExtracted))
            {
                continue;
            }

            var extension = Path.GetExtension(filePath);
            if (!AllowedExtensions.Contains(extension))
            {
                continue;
            }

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

            var (category, fileTypeLabel, fileModuleName) = classification.Classify(relativeToExtracted);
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

            var codeFile = new CodeFile
            {
                Id = Guid.NewGuid(),
                ProjectId = projectId,
                FileName = Path.GetFileName(filePath),
                FileType = fileTypeLabel,
                ModuleName = fileModuleName,
                Category = category,
                RelativePath = relativeToExtracted.Replace('\\', '/')
            };

            for (var i = 0; i < extracted.Count; i++)
            {
                var c = extracted[i];
                codeFile.Snippets.Add(new CodeSnippet
                {
                    Id = Guid.NewGuid(),
                    FileId = codeFile.Id,
                    Content = c.Source,
                    ChunkIndex = i,
                    SnippetClassName = c.ClassName,
                    SnippetModuleName = c.ModuleName
                });
            }

            project.Files.Add(codeFile);
        }

        await projects.AddAsync(project, cancellationToken);
        await projects.SaveChangesAsync(cancellationToken);

        await PersistSnippetsToDiskAsync(snippetProjectDir, project, cancellationToken);
        await PersistProjectStructureSnapshotAsync(extractedDir, snippetProjectDir, cancellationToken);

        return project;
    }

    private static bool IsIgnoredPath(string relativePath)
    {
        var segments = relativePath.Split(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar);
        return segments.Any(IgnoredPathSegments.Contains);
    }

    private static async Task PersistSnippetsToDiskAsync(string snippetsRoot, Project project,
        CancellationToken cancellationToken)
    {
        foreach (var file in project.Files)
        {
            foreach (var snippet in file.Snippets)
            {
                var moduleName = snippet.SnippetModuleName ?? file.ModuleName;
                var className = snippet.SnippetClassName ?? Path.GetFileNameWithoutExtension(file.FileName);
                var moduleDir = SanitizePathSegment(moduleName);
                var dir = Path.Combine(snippetsRoot, moduleDir);
                Directory.CreateDirectory(dir);

                var fileToken = $"{SanitizeFileNameToken(className)}.txt";
                var path = GetUniqueFilePath(dir, fileToken);
                await File.WriteAllTextAsync(path, snippet.Content, new UTF8Encoding(encoderShouldEmitUTF8Identifier: false),
                    cancellationToken);
            }
        }
    }

    private static async Task PersistProjectStructureSnapshotAsync(string extractedDir, string snippetProjectDir,
        CancellationToken cancellationToken)
    {
        var structureDir = Path.Combine(snippetProjectDir, "Structure");
        Directory.CreateDirectory(structureDir);

        var tree = GenerateProjectStructureTree(extractedDir);
        var outPath = Path.Combine(structureDir, "ProjectStructure.txt");
        await File.WriteAllTextAsync(outPath, tree, new UTF8Encoding(encoderShouldEmitUTF8Identifier: false), cancellationToken);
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

    private static string GetProjectNameOrFallback(Guid projectId, IFormFile archive)
    {
        // Prefer an explicit name if the pipeline ever provides one; fallback to uploaded filename.
        var fallback = Path.GetFileNameWithoutExtension(archive.FileName);
        if (!string.IsNullOrWhiteSpace(fallback))
        {
            return fallback;
        }

        return projectId.ToString("N");
    }

    private static string CreateUniqueDirectory(string desiredPath)
    {
        var basePath = desiredPath;
        if (!Directory.Exists(basePath))
        {
            Directory.CreateDirectory(basePath);
            return basePath;
        }

        for (var i = 2; i < 10_000; i++)
        {
            var candidate = $"{basePath}_{i}";
            if (!Directory.Exists(candidate))
            {
                Directory.CreateDirectory(candidate);
                return candidate;
            }
        }

        var guidCandidate = $"{basePath}_{Guid.NewGuid():N}";
        Directory.CreateDirectory(guidCandidate);
        return guidCandidate;
    }

    private static string SanitizePathSegment(string value)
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

    private static string GetUniqueFilePath(string directory, string fileName)
    {
        var candidate = Path.Combine(directory, fileName);
        if (!File.Exists(candidate))
        {
            return candidate;
        }

        var stem = Path.GetFileNameWithoutExtension(fileName);
        var ext = Path.GetExtension(fileName);
        for (var i = 2; i < 10_000; i++)
        {
            candidate = Path.Combine(directory, $"{stem}_{i}{ext}");
            if (!File.Exists(candidate))
            {
                return candidate;
            }
        }

        return Path.Combine(directory, $"{stem}_{Guid.NewGuid():N}{ext}");
    }
}
