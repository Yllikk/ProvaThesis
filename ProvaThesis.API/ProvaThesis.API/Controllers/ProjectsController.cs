using Microsoft.AspNetCore.Mvc;
using ProvaThesis.API.Contracts;
using ProvaThesis.API.Models.Enums;
using ProvaThesis.API.Repositories;
using ProvaThesis.API.Services.Abstractions;

namespace ProvaThesis.API.Controllers;

[ApiController]
[Route("api/[controller]")]
public sealed class ProjectsController(
    IProjectUploadService uploadService,
    IProjectRepository projects) : ControllerBase
{
    /// <summary>Upload a .zip or .rar project archive for extraction, indexing, and chunking.</summary>
    /// <param name="file">Archive file (.zip or .rar).</param>
    /// <param name="chunking">Chunking strategy: Structure (heuristic) or Length (size window).</param>
    [HttpPost("upload")]
    [RequestSizeLimit(200 * 1024 * 1024)]
    public async Task<ActionResult<ProjectUploadResponse>> Upload(
        IFormFile file,
        [FromQuery] ChunkingStrategy chunking = ChunkingStrategy.ByMaxLength,
        CancellationToken cancellationToken = default)
    {
        if (file == null || file.Length == 0)
        {
            return BadRequest("A non-empty archive file is required.");
        }

        try
        {
            var project = await uploadService.UploadAndProcessAsync(file, chunking, cancellationToken);
            var snippetCount = project.Files.Sum(f => f.Snippets.Count);
            var response = new ProjectUploadResponse(
                project.Id,
                project.Name,
                project.UploadDate,
                project.ChunkingStrategy.ToString(),
                project.Files.Count,
                snippetCount);
            return CreatedAtAction(nameof(GetFiles), new { id = project.Id }, response);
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

    [HttpGet("{id:guid}/files")]
    [ProducesResponseType(typeof(IReadOnlyList<CodeFileResponse>), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<IReadOnlyList<CodeFileResponse>>> GetFiles(Guid id, CancellationToken cancellationToken)
    {
        var project = await projects.GetByIdAsync(id, cancellationToken);
        if (project is null)
        {
            return NotFound();
        }

        var files = await projects.GetFilesByProjectAsync(id, cancellationToken);
        var dto = files.Select(f => new CodeFileResponse(f.Id, f.FileName, f.FileType, f.ModuleName, f.RelativePath)).ToList();
        return Ok(dto);
    }

    [HttpGet("{id:guid}/snippets")]
    [ProducesResponseType(typeof(IReadOnlyList<CodeSnippetResponse>), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<IReadOnlyList<CodeSnippetResponse>>> GetSnippets(Guid id, CancellationToken cancellationToken)
    {
        var project = await projects.GetByIdAsync(id, cancellationToken);
        if (project is null)
        {
            return NotFound();
        }

        var snippets = await projects.GetSnippetsByProjectAsync(id, cancellationToken);
        var dto = snippets
            .Select(s => new CodeSnippetResponse(s.Id, s.FileId, s.File.FileName, s.ChunkIndex, s.Content))
            .ToList();
        return Ok(dto);
    }
}
