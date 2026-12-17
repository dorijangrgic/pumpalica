using Pumpalica.Api.Domain.Entities;
using Pumpalica.Api.Domain.Enums;

namespace Pumpalica.Api.Features.Groups.Shared;

public sealed record GroupDetailsResponse(
    int Id,
    string Name,
    string TimeZone,
    GroupRole MyRole,
    IReadOnlyList<GroupMemberResponse> Members)
{
    /// <summary>The group as seen by one of its active members; needs members with their users loaded.</summary>
    public static GroupDetailsResponse From(Group group, int viewerId)
    {
        var activeMembers = group.Members.Where(m => m.IsActive).ToList();
        var myRole = activeMembers.Single(m => m.UserId == viewerId).Role;
        var members = activeMembers
            .OrderBy(m => m.JoinedAt)
            .Select(GroupMemberResponse.From)
            .ToList();

        return new GroupDetailsResponse(group.Id, group.Name, group.TimeZone, myRole, members);
    }
}
