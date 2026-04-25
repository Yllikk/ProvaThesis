namespace ProvaThesis.API.Models.Enums;

/// <summary>Selects how source files are split into <see cref="Entities.CodeSnippet"/> records.</summary>
public enum ChunkingStrategy
{
    /// <summary>Heuristic splits on type/member declarations (public, class, interface, etc.).</summary>
    ByStructure = 0,

    /// <summary>Fixed-size windows with newline-aware boundaries.</summary>
    ByMaxLength = 1
}
