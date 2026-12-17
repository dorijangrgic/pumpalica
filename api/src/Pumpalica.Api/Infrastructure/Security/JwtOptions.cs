namespace Pumpalica.Api.Infrastructure.Security;

public sealed class JwtOptions
{
    public const string SectionName = "Jwt";

    public string Issuer { get; set; } = "pumpalica-api";
    public string Audience { get; set; } = "pumpalica-app";

    /// <summary>HMAC-SHA256 key, at least 32 characters. Keep it in user secrets / Key Vault, never in git.</summary>
    public string SigningKey { get; set; } = string.Empty;

    public int AccessTokenLifetimeMinutes { get; set; } = 60;
}
