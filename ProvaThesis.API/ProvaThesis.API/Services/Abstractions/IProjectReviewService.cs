using ProvaThesis.API.Models.Reviews;

namespace ProvaThesis.API.Services.Abstractions;

public interface IProjectReviewService
{
    Task<ProjectFinalReview> ReviewProjectAsync(string projectName, CancellationToken cancellationToken = default);
}

