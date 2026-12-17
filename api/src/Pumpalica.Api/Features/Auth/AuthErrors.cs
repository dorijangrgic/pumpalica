using Pumpalica.Api.Domain.Common;

namespace Pumpalica.Api.Features.Auth;

public static class AuthErrors
{
    public static readonly Error EmailTaken =
        Error.Conflict("auth.email_taken", "Račun s tim e-mailom već postoji.");

    public static readonly Error UsernameTaken =
        Error.Conflict("auth.username_taken", "To korisničko ime je zauzeto.");

    public static readonly Error InvalidCredentials =
        Error.Unauthorized("auth.invalid_credentials", "Pogrešno korisničko ime, e-mail ili lozinka.");

    public static readonly Error InvalidRefreshToken =
        Error.Unauthorized("auth.invalid_refresh_token", "Sesija je istekla, prijavi se ponovno.");

    public static readonly Error InvalidLinkToken =
        Error.Validation("auth.invalid_token", "Link je neispravan ili je istekao.");

    public static readonly Error EmailAlreadyConfirmed =
        Error.Conflict("auth.email_already_confirmed", "E-mail je već potvrđen.");
}
