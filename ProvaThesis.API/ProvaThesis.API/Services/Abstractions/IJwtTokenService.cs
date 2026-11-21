using ProvaThesis.API.Models.Entities;

namespace ProvaThesis.API.Services.Abstractions;

public interface IJwtTokenService
{
    (string Token, DateTime ExpiresAt) CreateToken(User user);
}
