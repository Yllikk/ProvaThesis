using ProvaThesis.API.Models.Entities;

namespace ProvaThesis.API.Repositories;

public interface IProjectRepository
{
    Task<Project?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default);
    Task AddAsync(Project project, CancellationToken cancellationToken = default);
    Task SaveChangesAsync(CancellationToken cancellationToken = default);
    Task<IReadOnlyList<CodeFile>> GetFilesByProjectAsync(Guid projectId, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<CodeSnippet>> GetSnippetsByProjectAsync(Guid projectId, CancellationToken cancellationToken = default);
}
