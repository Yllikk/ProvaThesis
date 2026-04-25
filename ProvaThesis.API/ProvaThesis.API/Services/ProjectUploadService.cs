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
    ICodeChunkingService chunking,
    IProjectRepository projects,
    ILogger<ProjectUploadService> logger) : IProjectUploadService
{
    private static readonly HashSet<string> IgnoredPathSegments = new(StringComparer.OrdinalIgnoreCase)
    {
        "bin",
        "obj",
        "node_modules",
        ".git"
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
        var projectDir = Path.Combine(storageRoot, projectId.ToString("N"));
        var archivePath = Path.Combine(projectDir, $"upload{ext}");
        var extractedDir = Path.Combine(projectDir, "extracted");
        var snippetsDir = Path.Combine(projectDir, "snippets");

        Directory.CreateDirectory(projectDir);
        Directory.CreateDirectory(extractedDir);
        Directory.CreateDirectory(snippetsDir);

        logger.LogInformation("Saving archive for project {ProjectId} to {Path}", projectId, archivePath);
        await using (var output = new FileStream(archivePath, FileMode.Create, FileAccess.Write, FileShare.None,
                       bufferSize: 1 << 16, useAsync: true))
        {
            await archive.CopyToAsync(output, cancellationToken);
        }

        await archiveExtraction.ExtractAsync(archivePath, extractedDir, cancellationToken);

        var relativeProjectPath = Path.GetRelativePath(environment.ContentRootPath, projectDir);
        var project = new Project
        {
            Id = projectId,
            Name = Path.GetFileNameWithoutExtension(archive.FileName),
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

            var (category, fileTypeLabel, moduleName) = classification.Classify(relativeToExtracted);
            var chunks = chunking.Chunk(text, chunkingStrategy, options.LengthChunkMin, options.LengthChunkMax);
            if (chunks.Count == 0)
            {
                continue;
            }

            var codeFile = new CodeFile
            {
                Id = Guid.NewGuid(),
                ProjectId = projectId,
                FileName = Path.GetFileName(filePath),
                FileType = fileTypeLabel,
                ModuleName = moduleName,
                Category = category,
                RelativePath = relativeToExtracted.Replace('\\', '/')
            };

            for (var i = 0; i < chunks.Count; i++)
            {
                codeFile.Snippets.Add(new CodeSnippet
                {
                    Id = Guid.NewGuid(),
                    FileId = codeFile.Id,
                    Content = chunks[i],
                    ChunkIndex = i
                });
            }

            project.Files.Add(codeFile);
        }

        await projects.AddAsync(project, cancellationToken);
        await projects.SaveChangesAsync(cancellationToken);

        await PersistSnippetsToDiskAsync(snippetsDir, project, cancellationToken);

        return project;
    }

    private static bool IsIgnoredPath(string relativePath)
    {
        var segments = relativePath.Split(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar);
        return segments.Any(IgnoredPathSegments.Contains);
    }

    private static async Task PersistSnippetsToDiskAsync(string snippetsDir, Project project, CancellationToken cancellationToken)
    {
        foreach (var file in project.Files)
        {
            foreach (var snippet in file.Snippets)
            {
                var safeName = $"{file.Id:N}_{snippet.ChunkIndex}.txt";
                var path = Path.Combine(snippetsDir, safeName);
                await File.WriteAllTextAsync(path, snippet.Content, cancellationToken);
            }
        }
    }
}
