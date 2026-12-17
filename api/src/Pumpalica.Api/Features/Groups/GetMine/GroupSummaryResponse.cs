using Pumpalica.Api.Domain.Entities;
using Pumpalica.Api.Domain.Enums;

namespace Pumpalica.Api.Features.Groups.GetMine;

public sealed record GroupSummaryResponse(int Id, string Name, string TimeZone, GroupRole MyRole, int MemberCount)
{
    /// <summary>Needs the membership's group loaded.</summary>
    public static GroupSummaryResponse From(GroupMember membership, int memberCount) =>
        new(membership.GroupId, membership.Group.Name, membership.Group.TimeZone, membership.Role, memberCount);
}
