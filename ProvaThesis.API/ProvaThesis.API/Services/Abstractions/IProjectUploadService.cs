using ProvaThesis.API.Models.Entities;

namespace ProvaThesis.API.Services.Abstractions;

public interface IProjectUploadService
{
    Task<Project> UploadAndProcessAsync(IFormFile archive, int userId = 1,
        CancellationToken cancellationToken = default);
}
