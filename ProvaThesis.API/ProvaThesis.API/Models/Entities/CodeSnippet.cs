namespace ProvaThesis.API.Models.Entities;

public sealed class CodeSnippet
{
    public Guid Id { get; set; }
    public Guid FileId { get; set; }
    public CodeFile File { get; set; } = null!;

    public string Content { get; set; } = string.Empty;
    public int ChunkIndex { get; set; }

    /// <summary>Optional: used for on-disk snippet layout (one file per class).</summary>
    public string? SnippetClassName { get; set; }

    public string? SnippetModuleName { get; set; }
}
