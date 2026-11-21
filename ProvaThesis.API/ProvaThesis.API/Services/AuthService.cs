using Microsoft.EntityFrameworkCore;
using ProvaThesis.API.Contracts;
using ProvaThesis.API.Data;
using ProvaThesis.API.Models.Entities;
using ProvaThesis.API.Services.Abstractions;

namespace ProvaThesis.API.Services;

public sealed class AuthService(
    ApplicationDbContext db,
    IJwtTokenService jwtTokenService) : IAuthService
{
    public async Task<AuthResponse> RegisterAsync(RegisterRequest request, CancellationToken cancellationToken = default)
    {
        var email = NormalizeEmail(request.Email);
        var fullName = request.FullName.Trim();

        var exists = await db.Users.AnyAsync(u => u.Email == email, cancellationToken);
        if (exists)
        {
            throw new InvalidOperationException("An account with this email already exists.");
        }

        var now = DateTime.UtcNow;
        var user = new User
        {
            FullName = fullName,
            Email = email,
            PasswordHash = BCrypt.Net.BCrypt.HashPassword(request.Password),
            Role = "User",
            CreatedAt = now,
            LastLoginAt = now,
        };

        db.Users.Add(user);
        await db.SaveChangesAsync(cancellationToken);

        return CreateAuthResponse(user);
    }

    public async Task<AuthResponse?> LoginAsync(LoginRequest request, CancellationToken cancellationToken = default)
    {
        var email = NormalizeEmail(request.Email);
        var user = await db.Users.FirstOrDefaultAsync(u => u.Email == email, cancellationToken);
        if (user is null || !BCrypt.Net.BCrypt.Verify(request.Password, user.PasswordHash))
        {
            return null;
        }

        user.LastLoginAt = DateTime.UtcNow;
        await db.SaveChangesAsync(cancellationToken);

        return CreateAuthResponse(user);
    }

    public async Task<AuthUserResponse?> GetCurrentUserAsync(int userId, CancellationToken cancellationToken = default)
    {
        var user = await db.Users.AsNoTracking().FirstOrDefaultAsync(u => u.Id == userId, cancellationToken);
        return user is null ? null : ToUserResponse(user);
    }

    private AuthResponse CreateAuthResponse(User user)
    {
        var (token, expiresAt) = jwtTokenService.CreateToken(user);
        return new AuthResponse(token, expiresAt, ToUserResponse(user));
    }

    private static AuthUserResponse ToUserResponse(User user) =>
        new(user.Id, user.FullName, user.Email, user.Role, user.CreatedAt, user.LastLoginAt);

    private static string NormalizeEmail(string email) => email.Trim().ToLowerInvariant();
}
