using ProvaThesis.API.Models.Entities;

namespace ProvaThesis.API.Repositories;

public interface IProjectRepository
{
    Task<Project?> GetByIdAsync(int id, CancellationToken cancellationToken = default);
    Task<Project?> GetByProjectNameAsync(string projectName, CancellationToken cancellationToken = default);
    Task AddAsync(Project project, CancellationToken cancellationToken = default);
    Task SaveChangesAsync(CancellationToken cancellationToken = default);
    Task<IReadOnlyList<ProjectSnippet>> GetSnippetsByProjectIdAsync(int projectId, CancellationToken cancellationToken = default);
    Task SaveAnalysisAsync(int projectId, int overallScore, string analysisJson, DateTime analyzedAt,
        CancellationToken cancellationToken = default);
}
