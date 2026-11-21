namespace ProvaThesis.API.Services.Abstractions;

public interface IAiReviewService
{
    Task<string> ReviewModuleAsync(string prompt, CancellationToken cancellationToken = default);
}

