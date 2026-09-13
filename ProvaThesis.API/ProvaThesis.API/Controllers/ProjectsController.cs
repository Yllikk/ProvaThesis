using Microsoft.AspNetCore.Mvc;
using ProvaThesis.API.Contracts;
using ProvaThesis.API.Repositories;
using ProvaThesis.API.Services.Abstractions;

namespace ProvaThesis.API.Controllers;

[ApiController]
[Route("api/[controller]")]
public sealed class ProjectsController(
    IProjectUploadService uploadService,
    IProjectRepository projects) : ControllerBase
{
    /// <summary>Upload a .zip or .rar project archive for extraction and snippet indexing.</summary>
    [HttpPost("upload")]
    [RequestSizeLimit(200 * 1024 * 1024)]
    public async Task<ActionResult<ProjectUploadResponse>> Upload(
        IFormFile file,
        [FromQuery] int userId = 1,
        CancellationToken cancellationToken = default)
    {
        if (file == null || file.Length == 0)
        {
            return BadRequest("A non-empty archive file is required.");
        }

        try
        {
            var project = await uploadService.UploadAndProcessAsync(file, userId, cancellationToken);
            var response = new ProjectUploadResponse(
                project.Id,
                project.ProjectName,
                project.CreatedAt,
                project.Language,
                project.Status,
                project.Snippets.Count);
            return CreatedAtAction(nameof(GetSnippets), new { id = project.Id }, response);
        }
        catch (ArgumentException ex)
        {
            return BadRequest(ex.Message);
        }
        catch (NotSupportedException ex)
        {
            return BadRequest(ex.Message);
        }
    }

    [HttpGet("{id:int}/snippets")]
    [ProducesResponseType(typeof(IReadOnlyList<ProjectSnippetResponse>), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<IReadOnlyList<ProjectSnippetResponse>>> GetSnippets(int id,
        CancellationToken cancellationToken)
    {
        var project = await projects.GetByIdAsync(id, cancellationToken);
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
}
