using Pumpalica.Api.Domain.Entities;

namespace Pumpalica.Api.Features.Invitations.Shared;

public sealed record InvitationResponse(int Id, string Email, string InvitedBy, DateTime CreatedAt, DateTime ExpiresAt)
{
    public static InvitationResponse From(Invitation invitation, string invitedBy) =>
        new(invitation.Id, invitation.Email, invitedBy, invitation.CreatedAt, invitation.ExpiresAt);

    /// <summary>Needs the invitation's <see cref="Invitation.InvitedBy"/> loaded.</summary>
    public static InvitationResponse From(Invitation invitation) => From(invitation, invitation.InvitedBy.Username);
}
