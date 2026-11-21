namespace ProvaThesis.API.Models.Entities;

public sealed class Project
{
    public int Id { get; set; }
    public int UserId { get; set; }
    public User User { get; set; } = null!;
    public string ProjectName { get; set; } = string.Empty;
    public string? Description { get; set; }
    public string? Language { get; set; }
    public string Status { get; set; } = "Uploaded";
    public DateTime CreatedAt { get; set; }
    public DateTime? LastAnalyzedAt { get; set; }

    public ICollection<ProjectSnippet> Snippets { get; set; } = new List<ProjectSnippet>();
    public ICollection<ProjectAnalysis> Analyses { get; set; } = new List<ProjectAnalysis>();
}
