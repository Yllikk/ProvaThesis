namespace ProvaThesis.API.Models.Entities;

public sealed class ProjectSnippet
{
    public int Id { get; set; }
    public int ProjectId { get; set; }
    public Project Project { get; set; } = null!;

    public string ModuleName { get; set; } = string.Empty;
    public string FileGroupName { get; set; } = string.Empty;
    public string SnippetContent { get; set; } = string.Empty;
    public DateTime CreatedAt { get; set; }
}
