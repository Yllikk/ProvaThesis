namespace ProvaThesis.API.Options;

public sealed class JwtOptions
{
    public const string SectionName = "Jwt";

    public string Issuer { get; set; } = "ProvaThesis.API";

    public string Audience { get; set; } = "ProvaThesis.UI";

    /// <summary>HMAC signing key — use a long random secret in production (user-secrets / env).</summary>
    public string Key { get; set; } = string.Empty;

    public int ExpirationMinutes { get; set; } = 60 * 24;
}
