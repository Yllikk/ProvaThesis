using ProvaThesis.API.Models.Enums;

namespace ProvaThesis.API.Models.Entities;

public sealed class Project
{
    public Guid Id { get; set; }
    public string Name { get; set; } = string.Empty;
    public DateTimeOffset UploadDate { get; set; }

    public string OriginalArchiveFileName { get; set; } = string.Empty;
    public string RelativeStoragePath { get; set; } = string.Empty;
    public ChunkingStrategy ChunkingStrategy { get; set; }

    public ICollection<CodeFile> Files { get; set; } = new List<CodeFile>();
}
