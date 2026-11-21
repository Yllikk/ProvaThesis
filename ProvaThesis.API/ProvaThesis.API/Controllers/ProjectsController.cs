using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using ProvaThesis.API.Contracts;
using ProvaThesis.API.Repositories;
using ProvaThesis.API.Services.Abstractions;

namespace ProvaThesis.API.Controllers;

[ApiController]
[Authorize]
[Route("api/[controller]")]
public sealed class ProjectsController(
    IProjectUploadService uploadService,
    IProjectRepository projects,
    IProjectReviewService reviewService,
    ILogger<ProjectsController> logger) : ControllerBase
{
    [HttpGet]
    [ProducesResponseType(typeof(IReadOnlyList<ProjectListItemResponse>), StatusCodes.Status200OK)]
    public async Task<ActionResult<IReadOnlyList<ProjectListItemResponse>>> List(CancellationToken cancellationToken)
    {
        var userId = GetUserId();
        if (userId is null)
        {
            return Unauthorized();
        }

        var items = await projects.GetByUserIdAsync(userId.Value, cancellationToken);
        var ids = items.Select(p => p.Id).ToList();
        var counts = await projects.GetSnippetCountsAsync(ids, cancellationToken);
        var analyses = await projects.GetLatestAnalysesAsync(ids, cancellationToken);

        var dto = items.Select(p => new ProjectListItemResponse(
            p.Id,
            p.UserId,
            p.ProjectName,
            p.Description,
            p.Language,
            p.Status,
            p.CreatedAt,
            p.LastAnalyzedAt,
            counts.GetValueOrDefault(p.Id),
            analyses.TryGetValue(p.Id, out var analysis) ? analysis.OverallScore : null)).ToList();

        return Ok(dto);
    }

    [HttpGet("{id:int}")]
    [ProducesResponseType(typeof(ProjectDetailResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<ProjectDetailResponse>> GetById(int id, CancellationToken cancellationToken)
    {
        var userId = GetUserId();
        if (userId is null)
        {
            return Unauthorized();
        }

        var project = await projects.GetByIdForUserAsync(id, userId.Value, cancellationToken);
        if (project is null)
        {
            return NotFound();
        }

        var snippets = await projects.GetSnippetsByProjectIdAsync(id, cancellationToken);
        var dto = new ProjectDetailResponse(
            project.Id,
            project.UserId,
            project.ProjectName,
            project.Description,
            project.Language,
            project.Status,
            project.CreatedAt,
            project.LastAnalyzedAt,
            snippets.Count,
            snippets.Select(s => new ProjectSnippetSummaryResponse(s.Id, s.ModuleName, s.FileGroupName, s.CreatedAt))
                .ToList());

        return Ok(dto);
    }

    [HttpPut("{id:int}")]
    [ProducesResponseType(typeof(ProjectDetailResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<ProjectDetailResponse>> Update(
        int id,
        [FromBody] UpdateProjectRequest request,
        CancellationToken cancellationToken)
    {
        var userId = GetUserId();
        if (userId is null)
        {
            return Unauthorized();
        }

        var updated = await projects.UpdateMetadataForUserAsync(
            id,
            userId.Value,
            request.ProjectName,
            request.Description,
            request.Language,
            cancellationToken);

        if (updated is null)
        {
            return NotFound();
        }

        return await GetById(id, cancellationToken);
    }

    /// <summary>Upload a .zip or .rar project archive for extraction and snippet indexing.</summary>
    [HttpPost("upload")]
    [RequestSizeLimit(200 * 1024 * 1024)]
    public async Task<ActionResult<ProjectUploadResponse>> Upload(
        IFormFile file,
        [FromForm] string? description,
        [FromForm] string? projectName,
        [FromForm] string? language,
        CancellationToken cancellationToken = default)
    {
        if (file == null || file.Length == 0)
        {
            return BadRequest(new { message = "A non-empty archive file is required." });
        }

        var userId = GetUserId();
        if (userId is null)
        {
            return Unauthorized();
        }

        try
        {
            var project = await uploadService.UploadAndProcessAsync(
                file,
                userId.Value,
                description,
                projectName,
                language,
                cancellationToken);
            var response = new ProjectUploadResponse(
                project.Id,
                project.ProjectName,
                project.CreatedAt,
                project.Language,
                project.Status,
                project.Snippets.Count);
            return CreatedAtAction(nameof(GetById), new { id = project.Id }, response);
        }
        catch (ArgumentException ex)
        {
            return BadRequest(new { message = ex.Message });
        }
        catch (NotSupportedException ex)
        {
            return BadRequest(new { message = ex.Message });
        }
    }

    [HttpDelete("{id:int}")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> Delete(int id, CancellationToken cancellationToken)
    {
        var userId = GetUserId();
        if (userId is null)
        {
            return Unauthorized();
        }

        var deleted = await projects.DeleteForUserAsync(id, userId.Value, cancellationToken);
        return deleted ? NoContent() : NotFound();
    }

    [HttpGet("{id:int}/analysis")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> GetAnalysis(int id, CancellationToken cancellationToken)
    {
        var userId = GetUserId();
        if (userId is null)
        {
            return Unauthorized();
        }

        var project = await projects.GetByIdForUserAsync(id, userId.Value, cancellationToken);
        if (project is null)
        {
            return NotFound();
        }

        var analysis = await projects.GetLatestAnalysisAsync(id, cancellationToken);
        if (analysis is null)
        {
            return NotFound(new { message = "No analysis found for this project." });
        }

        return Content(analysis.AnalysisJson, "application/json");
    }

    [HttpPost("{id:int}/review")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> Review(int id, CancellationToken cancellationToken)
    {
        var userId = GetUserId();
        if (userId is null)
        {
            return Unauthorized();
        }

        try
        {
            var result = await reviewService.ReviewProjectByIdAsync(id, userId.Value, cancellationToken);
            return Ok(result);
        }
        catch (KeyNotFoundException ex)
        {
            logger.LogWarning(ex, "Project not found for review: {ProjectId}", id);
            return NotFound(new { message = ex.Message });
        }
        catch (InvalidOperationException ex)
        {
            logger.LogWarning(ex, "Project not ready for review: {ProjectId}", id);
            return BadRequest(new { message = ex.Message });
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Review failed for project {ProjectId}", id);
            return StatusCode(StatusCodes.Status500InternalServerError, new { message = "Review failed." });
        }
    }

    [HttpGet("{id:int}/snippets")]
    [ProducesResponseType(typeof(IReadOnlyList<ProjectSnippetResponse>), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<IReadOnlyList<ProjectSnippetResponse>>> GetSnippets(int id,
        CancellationToken cancellationToken)
    {
        var userId = GetUserId();
        if (userId is null)
        {
            return Unauthorized();
        }

        var project = await projects.GetByIdForUserAsync(id, userId.Value, cancellationToken);
        if (project is null)
        {
            return NotFound();
        }

        var snippets = await projects.GetSnippetsByProjectIdAsync(id, cancellationToken);
        var dto = snippets
            .Select(s => new ProjectSnippetResponse(s.Id, s.ModuleName, s.FileGroupName, s.SnippetContent, s.CreatedAt))
            .ToList();
        return Ok(dto);
    }

    private int? GetUserId()
    {
        var raw = User.FindFirstValue(ClaimTypes.NameIdentifier)
            ?? User.FindFirstValue("sub");
        return int.TryParse(raw, out var id) ? id : null;
    }
}
