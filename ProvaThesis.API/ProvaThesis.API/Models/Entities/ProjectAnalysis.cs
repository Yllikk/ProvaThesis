namespace ProvaThesis.API.Models.Entities;

public sealed class ProjectAnalysis
{
    public int Id { get; set; }
    public int ProjectId { get; set; }
    public Project Project { get; set; } = null!;

    public int OverallScore { get; set; }
    public string AnalysisJson { get; set; } = string.Empty;
    public DateTime CreatedAt { get; set; }
}
