using Pumpalica.Api.Common.Abstractions;

namespace Pumpalica.Api.Features.Auth.Shared;

/// <summary>Returned by register, login and refresh.</summary>
public sealed record AuthResponse(
    string AccessToken,
    DateTime AccessTokenExpiresAt,
    string RefreshToken,
    DateTime RefreshTokenExpiresAt)
{
    public static AuthResponse Create(AccessToken accessToken, string refreshToken, DateTime refreshTokenExpiresAt) =>
        new(accessToken.Token, accessToken.ExpiresAt, refreshToken, refreshTokenExpiresAt);
}
