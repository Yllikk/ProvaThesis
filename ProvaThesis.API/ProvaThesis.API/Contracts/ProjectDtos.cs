namespace ProvaThesis.API.Contracts;

public sealed record ProjectUploadResponse(
    int Id,
    string ProjectName,
    DateTime CreatedAt,
    string? Language,
    string Status,
    int SnippetCount);

public sealed record ProjectSnippetResponse(
    int Id,
    string ModuleName,
    string FileGroupName,
    string SnippetContent,
    DateTime CreatedAt);
