using Microsoft.EntityFrameworkCore;
using ProvaThesis.API.Data;
using ProvaThesis.API.Models.Entities;

namespace ProvaThesis.API.Repositories;

public sealed class ProjectRepository(ApplicationDbContext db) : IProjectRepository
{
    public Task<Project?> GetByIdAsync(int id, CancellationToken cancellationToken = default) =>
        db.Projects.AsNoTracking().FirstOrDefaultAsync(p => p.Id == id, cancellationToken);

    public Task<Project?> GetByIdForUserAsync(int id, int userId, CancellationToken cancellationToken = default) =>
        db.Projects.AsNoTracking()
            .FirstOrDefaultAsync(p => p.Id == id && p.UserId == userId, cancellationToken);

    public Task<Project?> GetByProjectNameAsync(string projectName, CancellationToken cancellationToken = default) =>
        db.Projects.AsNoTracking()
            .FirstOrDefaultAsync(p => p.ProjectName == projectName, cancellationToken);

    public async Task<IReadOnlyList<Project>> GetByUserIdAsync(int userId, CancellationToken cancellationToken = default)
    {
        return await db.Projects.AsNoTracking()
            .Where(p => p.UserId == userId)
            .OrderByDescending(p => p.CreatedAt)
            .ToListAsync(cancellationToken);
    }

    public async Task AddAsync(Project project, CancellationToken cancellationToken = default)
    {
        await db.Projects.AddAsync(project, cancellationToken);
    }

    public Task SaveChangesAsync(CancellationToken cancellationToken = default) =>
        db.SaveChangesAsync(cancellationToken);

    public async Task<bool> DeleteForUserAsync(int id, int userId, CancellationToken cancellationToken = default)
    {
        var project = await db.Projects.FirstOrDefaultAsync(p => p.Id == id && p.UserId == userId, cancellationToken);
        if (project is null)
        {
            return false;
        }

        db.Projects.Remove(project);
        await db.SaveChangesAsync(cancellationToken);
        return true;
    }

    public async Task<IReadOnlyList<ProjectSnippet>> GetSnippetsByProjectIdAsync(int projectId,
        CancellationToken cancellationToken = default)
    {
        return await db.ProjectSnippets.AsNoTracking()
            .Where(s => s.ProjectId == projectId)
            .OrderBy(s => s.ModuleName)
            .ThenBy(s => s.FileGroupName)
            .ToListAsync(cancellationToken);
    }

    public async Task<ProjectAnalysis?> GetLatestAnalysisAsync(int projectId,
        CancellationToken cancellationToken = default)
    {
        return await db.ProjectAnalyses.AsNoTracking()
            .Where(a => a.ProjectId == projectId)
            .OrderByDescending(a => a.CreatedAt)
            .FirstOrDefaultAsync(cancellationToken);
    }

    public async Task<IReadOnlyDictionary<int, int>> GetSnippetCountsAsync(IEnumerable<int> projectIds,
        CancellationToken cancellationToken = default)
    {
        var ids = projectIds.Distinct().ToList();
        if (ids.Count == 0)
        {
            return new Dictionary<int, int>();
        }

        return await db.ProjectSnippets.AsNoTracking()
            .Where(s => ids.Contains(s.ProjectId))
            .GroupBy(s => s.ProjectId)
            .Select(g => new { ProjectId = g.Key, Count = g.Count() })
            .ToDictionaryAsync(x => x.ProjectId, x => x.Count, cancellationToken);
    }

    public async Task<IReadOnlyDictionary<int, ProjectAnalysis>> GetLatestAnalysesAsync(IEnumerable<int> projectIds,
        CancellationToken cancellationToken = default)
    {
        var ids = projectIds.Distinct().ToList();
        if (ids.Count == 0)
        {
            return new Dictionary<int, ProjectAnalysis>();
        }

        var analyses = await db.ProjectAnalyses.AsNoTracking()
            .Where(a => ids.Contains(a.ProjectId))
            .OrderByDescending(a => a.CreatedAt)
            .ToListAsync(cancellationToken);

        return analyses
            .GroupBy(a => a.ProjectId)
            .ToDictionary(g => g.Key, g => g.First());
    }

    public async Task SaveAnalysisAsync(int projectId, int overallScore, string analysisJson, DateTime analyzedAt,
        CancellationToken cancellationToken = default)
    {
        var project = await db.Projects.FirstOrDefaultAsync(p => p.Id == projectId, cancellationToken);
        if (project is null)
        {
            throw new KeyNotFoundException($"Project not found: {projectId}");
        }

        await db.ProjectAnalyses.AddAsync(new ProjectAnalysis
        {
            ProjectId = projectId,
            OverallScore = overallScore,
            AnalysisJson = analysisJson,
            CreatedAt = analyzedAt
        }, cancellationToken);

        project.Status = "Analyzed";
        project.LastAnalyzedAt = analyzedAt;
        await db.SaveChangesAsync(cancellationToken);
    }

    public async Task<Project?> UpdateMetadataForUserAsync(
        int id,
        int userId,
        string? projectName,
        string? description,
        string? language,
        CancellationToken cancellationToken = default)
    {
        var project = await db.Projects.FirstOrDefaultAsync(p => p.Id == id && p.UserId == userId, cancellationToken);
        if (project is null)
        {
            return null;
        }

        if (!string.IsNullOrWhiteSpace(projectName))
        {
            project.ProjectName = projectName.Trim();
        }

        if (description is not null)
        {
            project.Description = string.IsNullOrWhiteSpace(description) ? null : description.Trim();
        }

        if (language is not null)
        {
            project.Language = string.IsNullOrWhiteSpace(language) ? null : language.Trim();
        }

        await db.SaveChangesAsync(cancellationToken);
        return project;
    }
}
