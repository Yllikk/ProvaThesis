using ProvaThesis.API.Models.Enums;

namespace ProvaThesis.API.Models.Entities;

public sealed class CodeFile
{
    public Guid Id { get; set; }
    public Guid ProjectId { get; set; }
    public Project Project { get; set; } = null!;

    public string FileName { get; set; } = string.Empty;
    public string FileType { get; set; } = string.Empty;
    public string ModuleName { get; set; } = string.Empty;
    public CodeFileCategory Category { get; set; }

    /// <summary>Path relative to extraction root (for debugging / display).</summary>
    public string RelativePath { get; set; } = string.Empty;

    public ICollection<CodeSnippet> Snippets { get; set; } = new List<CodeSnippet>();
}
