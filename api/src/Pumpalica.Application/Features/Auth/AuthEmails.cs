using System.Net;
using Pumpalica.Application.Abstractions;

namespace Pumpalica.Application.Features.Auth;

internal static class AuthEmails
{
    public static EmailMessage ConfirmEmail(string to, string nickname, string link) => new(
        to,
        "Potvrdi svoj e-mail za Pumpalica",
        $"<p>Bok {WebUtility.HtmlEncode(nickname)},</p><p>potvrdi e-mail klikom na <a href=\"{link}\">ovaj link</a>.</p>",
        $"Bok {nickname}, potvrdi e-mail na: {link}");

    public static EmailMessage ResetPassword(string to, string nickname, string link) => new(
        to,
        "Nova lozinka za Pumpalica",
        $"<p>Bok {WebUtility.HtmlEncode(nickname)},</p><p>novu lozinku postavi na <a href=\"{link}\">ovom linku</a>. Link vrijedi 1 sat.</p>",
        $"Bok {nickname}, novu lozinku postavi na: {link} (vrijedi 1 sat)");
}
