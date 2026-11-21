using System.ComponentModel.DataAnnotations;

namespace ProvaThesis.API.Contracts;

public sealed class RegisterRequest
{
    [Required, MaxLength(256)]
    public string FullName { get; set; } = string.Empty;

    [Required, EmailAddress, MaxLength(256)]
    public string Email { get; set; } = string.Empty;

    [Required, MinLength(6), MaxLength(128)]
    public string Password { get; set; } = string.Empty;
}

public sealed class LoginRequest
{
    [Required, EmailAddress, MaxLength(256)]
    public string Email { get; set; } = string.Empty;

    [Required, MaxLength(128)]
    public string Password { get; set; } = string.Empty;
}

public sealed record AuthUserResponse(
    int Id,
    string FullName,
    string Email,
    string Role,
    DateTime CreatedAt,
    DateTime? LastLoginAt);

public sealed record AuthResponse(
    string AccessToken,
    DateTime ExpiresAt,
    AuthUserResponse User);
