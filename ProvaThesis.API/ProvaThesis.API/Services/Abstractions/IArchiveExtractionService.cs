namespace ProvaThesis.API.Services.Abstractions;

public interface IArchiveExtractionService
{
    /// <summary>Extracts a .zip or .rar archive into <paramref name="destinationDirectory"/>.</summary>
    Task ExtractAsync(string archivePath, string destinationDirectory, CancellationToken cancellationToken = default);
}
