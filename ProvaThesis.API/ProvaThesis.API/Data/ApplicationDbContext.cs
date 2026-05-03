using Microsoft.EntityFrameworkCore;
using ProvaThesis.API.Models.Entities;
using ProvaThesis.API.Models.Enums;

namespace ProvaThesis.API.Data;

public sealed class ApplicationDbContext(DbContextOptions<ApplicationDbContext> options) : DbContext(options)
{
    public DbSet<Project> Projects => Set<Project>();
    public DbSet<CodeFile> CodeFiles => Set<CodeFile>();
    public DbSet<CodeSnippet> CodeSnippets => Set<CodeSnippet>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<Project>(e =>
        {
            e.HasKey(p => p.Id);
            e.Property(p => p.Name).HasMaxLength(512).IsRequired();
            e.Property(p => p.OriginalArchiveFileName).HasMaxLength(512).IsRequired();
            e.Property(p => p.RelativeStoragePath).HasMaxLength(1024).IsRequired();
            e.Property(p => p.ChunkingStrategy).HasConversion<int>();
            e.HasMany(p => p.Files)
                .WithOne(f => f.Project)
                .HasForeignKey(f => f.ProjectId)
                .OnDelete(DeleteBehavior.Cascade);
        });

        modelBuilder.Entity<CodeFile>(e =>
        {
            e.HasKey(f => f.Id);
            e.Property(f => f.FileName).HasMaxLength(512).IsRequired();
            e.Property(f => f.FileType).HasMaxLength(64).IsRequired();
            e.Property(f => f.ModuleName).HasMaxLength(256).IsRequired();
            e.Property(f => f.RelativePath).HasMaxLength(2048).IsRequired();
            e.Property(f => f.Category).HasConversion<int>();
            e.HasMany(f => f.Snippets)
                .WithOne(s => s.File)
                .HasForeignKey(s => s.FileId)
                .OnDelete(DeleteBehavior.Cascade);
        });

        modelBuilder.Entity<CodeSnippet>(e =>
        {
            e.HasKey(s => s.Id);
            e.Property(s => s.Content).IsRequired();
            e.Property(s => s.SnippetClassName).HasMaxLength(256);
            e.Property(s => s.SnippetModuleName).HasMaxLength(256);
            e.HasIndex(s => new { s.FileId, s.ChunkIndex });
        });
    }
}
