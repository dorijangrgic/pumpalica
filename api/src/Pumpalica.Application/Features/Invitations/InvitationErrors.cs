using Pumpalica.Domain.Common;

namespace Pumpalica.Application.Features.Invitations;

public static class InvitationErrors
{
    public static readonly Error NotFound =
        Error.NotFound("invitation.not_found", "Pozivnica ne postoji, iskorištena je ili je istekla.");

    public static readonly Error AlreadyMember =
        Error.Conflict("invitation.already_member", "Ta osoba je već član grupe.");

    public static readonly Error GroupFull =
        Error.Conflict("invitation.group_full", "Grupa je puna.");

    public static readonly Error WrongAccount =
        Error.Forbidden("invitation.wrong_account", "Pozivnica je poslana na drugu e-mail adresu.");
}
