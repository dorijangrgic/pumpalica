using System.Security.Claims;
using Microsoft.IdentityModel.JsonWebTokens;
using Pumpalica.Api.Common.Abstractions;
using Pumpalica.Api.Domain.Common;

namespace Pumpalica.Api.Common.Identity;

/// <summary>Reads the claims of <c>HttpContext.User</c> on every access, so it can be a singleton.</summary>
internal sealed class HttpCurrentUser(IHttpContextAccessor httpContextAccessor) : ICurrentUser
{
    private ClaimsPrincipal? Principal => httpContextAccessor.HttpContext?.User;

    public bool IsAuthenticated => Principal?.Identity?.IsAuthenticated == true;

    public int Id => int.Parse(Claim(JwtRegisteredClaimNames.Sub)
        ?? throw new InvalidOperationException("The request has no authenticated user."));

    public string Email => Claim(JwtRegisteredClaimNames.Email) ?? string.Empty;

    public string Username => Claim(JwtRegisteredClaimNames.PreferredUsername) ?? string.Empty;

    public TimeZoneInfo TimeZone
    {
        get
        {
            var timeZoneId = Claim(PumpalicaClaims.TimeZone);
            return TimeZones.IsValid(timeZoneId)
                ? TimeZoneInfo.FindSystemTimeZoneById(timeZoneId!)
                : TimeZoneInfo.Utc;
        }
    }

    private string? Claim(string type) => Principal?.FindFirstValue(type);
}
