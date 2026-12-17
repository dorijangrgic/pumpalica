using Pumpalica.Api.Domain.Entities;
using Pumpalica.Api.Domain.Enums;

namespace Pumpalica.Api.Features.Groups.Shared;

public sealed record GroupMemberResponse(int UserId, string Username, GroupRole Role, DateTime JoinedAt)
{
    /// <summary>Needs the member's user loaded.</summary>
    public static GroupMemberResponse From(GroupMember member) =>
        new(member.UserId, member.User.Username, member.Role, member.JoinedAt);
}
