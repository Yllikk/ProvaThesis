using ProvaThesis.API.Models.Reviews;

namespace ProvaThesis.API.Services.Abstractions;

public interface IReviewStorageService
{
    Task SaveModuleReviewAsync(string projectName, ModuleReview review, CancellationToken cancellationToken = default);
    Task SaveFinalReviewAsync(string projectName, ProjectFinalReview finalReview, CancellationToken cancellationToken = default);
}

