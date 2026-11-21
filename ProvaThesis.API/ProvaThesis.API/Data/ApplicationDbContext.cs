using Microsoft.EntityFrameworkCore;
using ProvaThesis.API.Models.Entities;

namespace ProvaThesis.API.Data;

public sealed class ApplicationDbContext(DbContextOptions<ApplicationDbContext> options) : DbContext(options)
{
    public DbSet<User> Users => Set<User>();
    public DbSet<Project> Projects => Set<Project>();
    public DbSet<ProjectSnippet> ProjectSnippets => Set<ProjectSnippet>();
    public DbSet<ProjectAnalysis> ProjectAnalyses => Set<ProjectAnalysis>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<User>(e =>
        {
            e.ToTable("Users");
            e.HasKey(u => u.Id);
            e.Property(u => u.FullName).HasMaxLength(256).IsRequired();
            e.Property(u => u.Email).HasMaxLength(256).IsRequired();
            e.HasIndex(u => u.Email).IsUnique();
            e.Property(u => u.PasswordHash).IsRequired();
            e.Property(u => u.Role).HasMaxLength(64).IsRequired();
            e.Property(u => u.LastLoginAt);
            e.HasMany(u => u.Projects)
                .WithOne(p => p.User)
                .HasForeignKey(p => p.UserId)
                .OnDelete(DeleteBehavior.Restrict);
        });

        modelBuilder.Entity<Project>(e =>
        {
            e.ToTable("Projects");
            e.HasKey(p => p.Id);
            e.Property(p => p.ProjectName).HasMaxLength(512).IsRequired();
            e.Property(p => p.Description).HasMaxLength(4000);
            e.Property(p => p.Language).HasMaxLength(64);
            e.Property(p => p.Status).HasMaxLength(64).IsRequired();
            e.HasMany(p => p.Snippets)
                .WithOne(s => s.Project)
                .HasForeignKey(s => s.ProjectId)
                .OnDelete(DeleteBehavior.Cascade);
            e.HasMany(p => p.Analyses)
                .WithOne(a => a.Project)
                .HasForeignKey(a => a.ProjectId)
                .OnDelete(DeleteBehavior.Cascade);
        });

        modelBuilder.Entity<ProjectSnippet>(e =>
        {
            e.ToTable("ProjectSnippets");
            e.HasKey(s => s.Id);
            e.Property(s => s.ModuleName).HasMaxLength(256).IsRequired();
            e.Property(s => s.FileGroupName).HasMaxLength(512).IsRequired();
            e.Property(s => s.SnippetContent).IsRequired();
            e.HasIndex(s => new { s.ProjectId, s.ModuleName, s.FileGroupName });
        });

        modelBuilder.Entity<ProjectAnalysis>(e =>
        {
            e.ToTable("ProjectAnalyses");
            e.HasKey(a => a.Id);
            e.Property(a => a.Id).UseIdentityColumn();
            e.Property(a => a.OverallScore).IsRequired();
            e.Property(a => a.AnalysisJson).IsRequired();
            e.Property(a => a.CreatedAt).IsRequired();
        });
    }
}
