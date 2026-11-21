using ProvaThesis.API.Contracts;

namespace ProvaThesis.API.Services.Abstractions;

public interface IAuthService
{
    Task<AuthResponse> RegisterAsync(RegisterRequest request, CancellationToken cancellationToken = default);

    Task<AuthResponse?> LoginAsync(LoginRequest request, CancellationToken cancellationToken = default);

    Task<AuthUserResponse?> GetCurrentUserAsync(int userId, CancellationToken cancellationToken = default);
}
