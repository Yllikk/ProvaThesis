namespace ProvaThesis.API.Services.Abstractions;

public sealed record ExtractedClassSnippet(string ClassName, string ModuleName, string Source);

public interface IClassSnippetExtractor
{
    /// <summary>Extracts full type bodies (class / interface / record). Merges partial declarations with the same name.</summary>
    IReadOnlyList<ExtractedClassSnippet> Extract(string source, string fileExtension);
}
