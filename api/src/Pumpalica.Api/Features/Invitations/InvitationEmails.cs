using System.Net;
using Pumpalica.Api.Common.Abstractions;

namespace Pumpalica.Api.Features.Invitations;

internal static class InvitationEmails
{
    public static EmailMessage Invitation(string to, string inviter, string groupName, string link) => new(
        to,
        $"{inviter} te poziva u grupu {groupName}",
        $"<p>{WebUtility.HtmlEncode(inviter)} te poziva u Pumpalica grupu <b>{WebUtility.HtmlEncode(groupName)}</b>.</p><p><a href=\"{link}\">Pridruži se</a> (link vrijedi 7 dana).</p>",
        $"{inviter} te poziva u Pumpalica grupu {groupName}. Pridruži se: {link}");
}
