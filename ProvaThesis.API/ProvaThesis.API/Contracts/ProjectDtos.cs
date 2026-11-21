namespace ProvaThesis.API.Contracts;

public sealed record ProjectListItemResponse(
    int Id,
    int UserId,
    string ProjectName,
    string? Description,
    string? Language,
    string Status,
    DateTime CreatedAt,
    DateTime? LastAnalyzedAt,
    int SnippetCount,
    int? LatestOverallScore);

public sealed record ProjectDetailResponse(
    int Id,
    int UserId,
    string ProjectName,
    string? Description,
    string? Language,
    string Status,
    DateTime CreatedAt,
    DateTime? LastAnalyzedAt,
    int SnippetCount,
    IReadOnlyList<ProjectSnippetSummaryResponse> Snippets);

public sealed record ProjectSnippetSummaryResponse(
    int Id,
    string ModuleName,
    string FileGroupName,
    DateTime CreatedAt);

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

public sealed record UpdateProjectRequest(
    string? ProjectName,
    string? Description,
    string? Language);

public sealed record ProjectAnalysisResponse(
    int ProjectId,
    string ProjectName,
    int OverallScore,
    DateTime AnalyzedAt,
    string AnalysisJson);
