namespace ProvaThesis.API.Contracts;

public sealed record ProjectUploadResponse(
    Guid Id,
    string Name,
    DateTimeOffset UploadDate,
    string ChunkingStrategy,
    int FileCount,
    int SnippetCount);

public sealed record CodeFileResponse(
    Guid Id,
    string FileName,
    string FileType,
    string ModuleName,
    string RelativePath);

public sealed record CodeSnippetResponse(
    Guid Id,
    Guid FileId,
    string FileName,
    int ChunkIndex,
    string Content);
