using Pumpalica.Api.Domain.Entities;

namespace Pumpalica.Api.Features.Invitations.Preview;

public sealed record InvitationPreviewResponse(
    string GroupName,
    string InvitedBy,
    string Email,
    bool HasAccount,
    DateTime ExpiresAt)
{
    /// <summary>Needs the invitation's group and inviter loaded.</summary>
    public static InvitationPreviewResponse From(Invitation invitation, bool hasAccount) =>
        new(invitation.Group.Name, invitation.InvitedBy.Username, invitation.Email, hasAccount, invitation.ExpiresAt);
}
