using ProvaThesis.API.Models.Entities;

namespace ProvaThesis.API.Repositories;

public interface IProjectRepository
{
    Task<Project?> GetByIdAsync(int id, CancellationToken cancellationToken = default);

    Task<Project?> GetByIdForUserAsync(int id, int userId, CancellationToken cancellationToken = default);

    Task<Project?> GetByProjectNameAsync(string projectName, CancellationToken cancellationToken = default);

    Task<IReadOnlyList<Project>> GetByUserIdAsync(int userId, CancellationToken cancellationToken = default);

    Task AddAsync(Project project, CancellationToken cancellationToken = default);

    Task SaveChangesAsync(CancellationToken cancellationToken = default);

    Task<bool> DeleteForUserAsync(int id, int userId, CancellationToken cancellationToken = default);

    Task<IReadOnlyList<ProjectSnippet>> GetSnippetsByProjectIdAsync(int projectId,
        CancellationToken cancellationToken = default);

    Task<ProjectAnalysis?> GetLatestAnalysisAsync(int projectId, CancellationToken cancellationToken = default);

    Task<IReadOnlyDictionary<int, int>> GetSnippetCountsAsync(IEnumerable<int> projectIds,
        CancellationToken cancellationToken = default);

    Task<IReadOnlyDictionary<int, ProjectAnalysis>> GetLatestAnalysesAsync(IEnumerable<int> projectIds,
        CancellationToken cancellationToken = default);

    Task SaveAnalysisAsync(int projectId, int overallScore, string analysisJson, DateTime analyzedAt,
        CancellationToken cancellationToken = default);

    Task<Project?> UpdateMetadataForUserAsync(
        int id,
        int userId,
        string? projectName,
        string? description,
        string? language,
        CancellationToken cancellationToken = default);
}
