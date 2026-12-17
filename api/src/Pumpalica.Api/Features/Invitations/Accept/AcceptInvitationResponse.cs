using Pumpalica.Api.Domain.Entities;

namespace Pumpalica.Api.Features.Invitations.Accept;

public sealed record AcceptInvitationResponse(int GroupId, string GroupName)
{
    public static AcceptInvitationResponse From(Group group) => new(group.Id, group.Name);
}
