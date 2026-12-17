using System.Security.Claims;
using Microsoft.IdentityModel.JsonWebTokens;

namespace Pumpalica.Api.Common;

public static class ClaimsPrincipalExtensions
{
    public static int GetUserId(this ClaimsPrincipal user) =>
        int.Parse(user.FindFirstValue(JwtRegisteredClaimNames.Sub)
            ?? throw new InvalidOperationException("Access token has no subject."));
}
