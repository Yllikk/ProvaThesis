using Microsoft.EntityFrameworkCore;
using ProvaThesis.API.Data;
using ProvaThesis.API.Models.Entities;

namespace ProvaThesis.API.Repositories;

public sealed class ProjectRepository(ApplicationDbContext db) : IProjectRepository
{
    public Task<Project?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default) =>
        db.Projects.AsNoTracking().FirstOrDefaultAsync(p => p.Id == id, cancellationToken);

    public async Task AddAsync(Project project, CancellationToken cancellationToken = default)
    {
        await db.Projects.AddAsync(project, cancellationToken);
    }

    public Task SaveChangesAsync(CancellationToken cancellationToken = default) =>
        db.SaveChangesAsync(cancellationToken);

    public async Task<IReadOnlyList<CodeFile>> GetFilesByProjectAsync(Guid projectId, CancellationToken cancellationToken = default)
    {
        return await db.CodeFiles.AsNoTracking()
            .Where(f => f.ProjectId == projectId)
            .OrderBy(f => f.RelativePath)
            .ToListAsync(cancellationToken);
    }

    public async Task<IReadOnlyList<CodeSnippet>> GetSnippetsByProjectAsync(Guid projectId, CancellationToken cancellationToken = default)
    {
        return await db.CodeSnippets.AsNoTracking()
            .Include(s => s.File)
            .Where(s => s.File.ProjectId == projectId)
            .OrderBy(s => s.File.RelativePath)
            .ThenBy(s => s.ChunkIndex)
            .ToListAsync(cancellationToken);
    }
}
