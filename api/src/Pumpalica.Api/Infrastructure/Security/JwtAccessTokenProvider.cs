using Microsoft.Extensions.Options;
using Microsoft.IdentityModel.JsonWebTokens;
using Microsoft.IdentityModel.Tokens;
using Pumpalica.Api.Application.Identity;
using Pumpalica.Api.Application.Security;
using Pumpalica.Api.Domain.Entities;
using System.Security.Claims;
using System.Text;

namespace Pumpalica.Api.Infrastructure.Security;

internal sealed class JwtAccessTokenProvider(IOptions<JwtOptions> options, TimeProvider timeProvider) : IAccessTokenProvider
{
    private readonly JwtOptions _options = options.Value;

    public AccessToken Create(User user)
    {
        var now = timeProvider.GetUtcNow().UtcDateTime;
        var expiresAt = now.AddMinutes(_options.AccessTokenLifetimeMinutes);
        var key = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(_options.SigningKey));

        var descriptor = new SecurityTokenDescriptor
        {
            Issuer = _options.Issuer,
            Audience = _options.Audience,
            IssuedAt = now,
            NotBefore = now,
            Expires = expiresAt,
            SigningCredentials = new SigningCredentials(key, SecurityAlgorithms.HmacSha256),
            Subject = new ClaimsIdentity(
            [
                new Claim(JwtRegisteredClaimNames.Sub, user.Id.ToString()),
                new Claim(JwtRegisteredClaimNames.Email, user.Email),
                new Claim(JwtRegisteredClaimNames.PreferredUsername, user.Username),
                new Claim(PumpalicaClaims.TimeZone, user.TimeZone),
                new Claim(JwtRegisteredClaimNames.Jti, Guid.NewGuid().ToString())
            ])
        };

        return new AccessToken(new JsonWebTokenHandler().CreateToken(descriptor), expiresAt);
    }
}
