namespace ProvaThesis.API.Options;

public sealed class ProjectStorageOptions
{
    public const string SectionName = "ProjectStorage";

    /// <summary>Relative to content root (e.g. Data/Projects).</summary>
    public string RootPath { get; set; } = "Data/Projects";

    /// <summary>Minimum inclusive length for length-based chunks.</summary>
    public int LengthChunkMin { get; set; } = 1000;

    /// <summary>Maximum inclusive length for length-based chunks.</summary>
    public int LengthChunkMax { get; set; } = 1500;
}
