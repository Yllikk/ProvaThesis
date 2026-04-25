using ProvaThesis.API.Models.Entities;
using ProvaThesis.API.Models.Enums;

namespace ProvaThesis.API.Services.Abstractions;

public interface IProjectUploadService
{
    Task<Project> UploadAndProcessAsync(IFormFile archive, ChunkingStrategy chunkingStrategy, CancellationToken cancellationToken = default);
}
