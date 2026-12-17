using System.Net;
using Pumpalica.Api.Common.Abstractions;

namespace Pumpalica.Api.Features.Auth;

internal static class AuthEmails
{
    public static EmailMessage ConfirmEmail(string to, string username, string link) => new(
        to,
        "Potvrdi svoj e-mail za Pumpalica",
        $"<p>Bok {WebUtility.HtmlEncode(username)},</p><p>potvrdi e-mail klikom na <a href=\"{link}\">ovaj link</a>.</p>",
        $"Bok {username}, potvrdi e-mail na: {link}");

    public static EmailMessage ResetPassword(string to, string username, string link) => new(
        to,
        "Nova lozinka za Pumpalica",
        $"<p>Bok {WebUtility.HtmlEncode(username)},</p><p>novu lozinku postavi na <a href=\"{link}\">ovom linku</a>. Link vrijedi 1 sat.</p>",
        $"Bok {username}, novu lozinku postavi na: {link} (vrijedi 1 sat)");
}
