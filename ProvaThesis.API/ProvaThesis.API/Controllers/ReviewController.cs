using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using ProvaThesis.API.Models.Reviews;
using ProvaThesis.API.Services.Abstractions;

namespace ProvaThesis.API.Controllers;

[ApiController]
[Authorize]
[Route("api/review")]
[Produces("application/json")]
public sealed class ReviewController(IProjectReviewService reviewService, ILogger<ReviewController> logger) : ControllerBase
{
    [HttpPost("{projectName}")]
    [ProducesResponseType(typeof(ProjectFinalReview), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status500InternalServerError)]
    public async Task<ActionResult<ProjectFinalReview>> ReviewProject(string projectName, CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(projectName))
        {
            return BadRequest("Project name is required.");
        }

        try
        {
            var result = await reviewService.ReviewProjectAsync(projectName, cancellationToken);
            return Ok(result);
        }
        catch (KeyNotFoundException ex)
        {
            logger.LogWarning(ex, "Project not found: {ProjectName}", projectName);
            return NotFound(new { message = ex.Message });
        }
        catch (InvalidOperationException ex)
        {
            logger.LogWarning(ex, "Project not ready for review: {ProjectName}", projectName);
            return BadRequest(new { message = ex.Message });
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Review failed for project {ProjectName}", projectName);
            return StatusCode(StatusCodes.Status500InternalServerError, new { message = "Review failed." });
        }
    }
}
