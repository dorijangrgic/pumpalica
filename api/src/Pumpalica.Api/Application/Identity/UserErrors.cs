using Pumpalica.Api.Domain.Common;

namespace Pumpalica.Api.Application.Identity;

/// <summary>Errors about users that several features return.</summary>
public static class UserErrors
{
    public static readonly Error UserNotFound =
        Error.NotFound("user.not_found", "Korisnik ne postoji.");
}
