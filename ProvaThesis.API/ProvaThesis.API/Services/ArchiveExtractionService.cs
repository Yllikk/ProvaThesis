using System.IO.Compression;
using System.Text;
using ProvaThesis.API.Services.Abstractions;
using SharpCompress.Archives;

namespace ProvaThesis.API.Services;

public sealed class ArchiveExtractionService(ILogger<ArchiveExtractionService> logger) : IArchiveExtractionService
{
    public async Task ExtractAsync(string archivePath, string destinationDirectory, CancellationToken cancellationToken = default)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(archivePath);
        ArgumentException.ThrowIfNullOrWhiteSpace(destinationDirectory);

        Directory.CreateDirectory(destinationDirectory);
        var ext = Path.GetExtension(archivePath);

        if (string.Equals(ext, ".zip", StringComparison.OrdinalIgnoreCase))
        {
            await ExtractZipAsync(archivePath, destinationDirectory, cancellationToken);
            return;
        }

        if (string.Equals(ext, ".rar", StringComparison.OrdinalIgnoreCase))
        {
            await Task.Run(() => ExtractRar(archivePath, destinationDirectory, cancellationToken), cancellationToken);
            return;
        }

        throw new NotSupportedException($"Archive format '{ext}' is not supported. Use .zip or .rar.");
    }

    private static async Task ExtractZipAsync(string archivePath, string destinationDirectory, CancellationToken cancellationToken)
    {
        await using var fs = new FileStream(archivePath, FileMode.Open, FileAccess.Read, FileShare.Read,
            bufferSize: 1 << 16, useAsync: true);
        using var zip = new ZipArchive(fs, ZipArchiveMode.Read, leaveOpen: false, Encoding.UTF8);

        var destRoot = Path.GetFullPath(destinationDirectory).TrimEnd(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar)
                       + Path.DirectorySeparatorChar;

        foreach (var entry in zip.Entries)
        {
            cancellationToken.ThrowIfCancellationRequested();

            if (string.IsNullOrEmpty(entry.Name))
            {
                continue;
            }

            var entryName = entry.FullName.Replace('/', Path.DirectorySeparatorChar);
            var destinationPath = Path.GetFullPath(Path.Combine(destinationDirectory, entryName));

            if (!destinationPath.StartsWith(destRoot, StringComparison.Ordinal))
            {
                continue;
            }

            if (entryName.EndsWith(Path.DirectorySeparatorChar) || entryName.EndsWith('/'))
            {
                Directory.CreateDirectory(destinationPath);
                continue;
            }

            var dir = Path.GetDirectoryName(destinationPath);
            if (!string.IsNullOrEmpty(dir))
            {
                Directory.CreateDirectory(dir);
            }

            await using var entryStream = entry.Open();
            await using var outStream = new FileStream(destinationPath, FileMode.Create, FileAccess.Write, FileShare.None,
                bufferSize: 1 << 16, useAsync: true);
            await entryStream.CopyToAsync(outStream, cancellationToken);
        }
    }

    private void ExtractRar(string archivePath, string destinationDirectory, CancellationToken cancellationToken)
    {
        using var archive = ArchiveFactory.OpenArchive(archivePath);

        var destRoot = Path.GetFullPath(destinationDirectory).TrimEnd(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar)
                       + Path.DirectorySeparatorChar;

        foreach (var entry in archive.Entries.Where(e => !e.IsDirectory))
        {
            cancellationToken.ThrowIfCancellationRequested();

            var entryKey = entry.Key;
            if (string.IsNullOrEmpty(entryKey))
            {
                continue;
            }

            var entryName = entryKey
                .Replace('/', Path.DirectorySeparatorChar)
                .Replace('\\', Path.DirectorySeparatorChar);
            var destinationPath = Path.GetFullPath(Path.Combine(destinationDirectory, entryName));

            if (!destinationPath.StartsWith(destRoot, StringComparison.Ordinal))
            {
                logger.LogWarning("Skipping unsafe archive path: {Entry}", entryKey);
                continue;
            }

            var dir = Path.GetDirectoryName(destinationPath);
            if (!string.IsNullOrEmpty(dir))
            {
                Directory.CreateDirectory(dir);
            }

            entry.WriteToFile(destinationPath, new SharpCompress.Common.ExtractionOptions
            {
                ExtractFullPath = false,
                Overwrite = true
            });
        }
    }
}
