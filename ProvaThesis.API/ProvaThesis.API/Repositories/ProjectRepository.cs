using Microsoft.EntityFrameworkCore;
using ProvaThesis.API.Data;
using ProvaThesis.API.Models.Entities;

namespace ProvaThesis.API.Repositories;

public sealed class ProjectRepository(ApplicationDbContext db) : IProjectRepository
{
    public Task<Project?> GetByIdAsync(int id, CancellationToken cancellationToken = default) =>
        db.Projects.AsNoTracking().FirstOrDefaultAsync(p => p.Id == id, cancellationToken);

    public Task<Project?> GetByProjectNameAsync(string projectName, CancellationToken cancellationToken = default) =>
        db.Projects.AsNoTracking()
            .FirstOrDefaultAsync(p => p.ProjectName == projectName, cancellationToken);

    public async Task AddAsync(Project project, CancellationToken cancellationToken = default)
    {
        await db.Projects.AddAsync(project, cancellationToken);
    }

    public Task SaveChangesAsync(CancellationToken cancellationToken = default) =>
        db.SaveChangesAsync(cancellationToken);

    public async Task<IReadOnlyList<ProjectSnippet>> GetSnippetsByProjectIdAsync(int projectId,
        CancellationToken cancellationToken = default)
    {
        return await db.ProjectSnippets.AsNoTracking()
            .Where(s => s.ProjectId == projectId)
            .OrderBy(s => s.ModuleName)
            .ThenBy(s => s.FileGroupName)
            .ToListAsync(cancellationToken);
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
}
