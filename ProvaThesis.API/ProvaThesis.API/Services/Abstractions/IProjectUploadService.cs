using ProvaThesis.API.Models.Entities;

namespace ProvaThesis.API.Services.Abstractions;

public interface IProjectUploadService
{
    Task<Project> UploadAndProcessAsync(
        IFormFile archive,
        int userId,
        string? description = null,
        string? projectNameOverride = null,
        string? languageOverride = null,
        CancellationToken cancellationToken = default);
}
