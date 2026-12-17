using Pumpalica.Application.Abstractions;
using Pumpalica.Application.Common;
using Pumpalica.Domain.Common;
using Pumpalica.Domain.Entities;
using Pumpalica.Domain.Enums;

namespace Pumpalica.Application.Features.Groups;

public interface IGroupService
{
    Task<Result<GroupDetailsResponse>> CreateAsync(int userId, CreateGroupRequest request, CancellationToken cancellationToken);
    Task<Result<IReadOnlyList<GroupSummaryResponse>>> GetMineAsync(int userId, CancellationToken cancellationToken);
    Task<Result<GroupDetailsResponse>> GetAsync(int userId, int groupId, CancellationToken cancellationToken);
    Task<Result<GroupDetailsResponse>> UpdateAsync(int userId, int groupId, UpdateGroupRequest request, CancellationToken cancellationToken);
    Task<Result> RemoveMemberAsync(int userId, int groupId, int memberUserId, CancellationToken cancellationToken);
}

internal sealed class GroupService(
    IGroupRepository repository,
    IUnitOfWork unitOfWork,
    TimeProvider timeProvider) : IGroupService
{
    private DateTime UtcNow => timeProvider.GetUtcNow().UtcDateTime;

    public async Task<Result<GroupDetailsResponse>> CreateAsync(int userId, CreateGroupRequest request, CancellationToken cancellationToken)
    {
        var group = new Group
        {
            Name = request.Name.Trim(),
            TimeZone = request.TimeZone ?? TimeZones.Default,
            CreatedById = userId,
            CreatedAt = UtcNow,
            Members = [new GroupMember { UserId = userId, Role = GroupRole.Admin, JoinedAt = UtcNow }]
        };
        repository.Add(group);
        await unitOfWork.SaveChangesAsync(cancellationToken);

        return await GetAsync(userId, group.Id, cancellationToken);
    }

    public async Task<Result<IReadOnlyList<GroupSummaryResponse>>> GetMineAsync(int userId, CancellationToken cancellationToken)
    {
        var memberships = await repository.GetMembershipsOfUserAsync(userId, cancellationToken);
        var counts = await repository.CountActiveMembersAsync(memberships.Select(m => m.GroupId).ToList(), cancellationToken);

        IReadOnlyList<GroupSummaryResponse> groups = memberships
            .Select(m => new GroupSummaryResponse(m.GroupId, m.Group.Name, m.Group.TimeZone, m.Role, counts.GetValueOrDefault(m.GroupId)))
            .OrderBy(g => g.Name)
            .ToList();
        return Result.Success(groups);
    }

    public async Task<Result<GroupDetailsResponse>> GetAsync(int userId, int groupId, CancellationToken cancellationToken)
    {
        var groupResult = await GetGroupForMemberAsync(userId, groupId, cancellationToken);
        return groupResult.IsSuccess ? ToDetails(groupResult.Value, userId) : groupResult.Error;
    }

    public async Task<Result<GroupDetailsResponse>> UpdateAsync(int userId, int groupId, UpdateGroupRequest request, CancellationToken cancellationToken)
    {
        var groupResult = await GetGroupForMemberAsync(userId, groupId, cancellationToken);
        if (groupResult.IsFailure)
        {
            return groupResult.Error;
        }

        var group = groupResult.Value;
        if (!IsAdmin(group, userId))
        {
            return GroupErrors.AdminOnly;
        }

        group.Name = request.Name?.Trim() ?? group.Name;
        group.TimeZone = request.TimeZone ?? group.TimeZone;
        await unitOfWork.SaveChangesAsync(cancellationToken);

        return ToDetails(group, userId);
    }

    public async Task<Result> RemoveMemberAsync(int userId, int groupId, int memberUserId, CancellationToken cancellationToken)
    {
        var groupResult = await GetGroupForMemberAsync(userId, groupId, cancellationToken);
        if (groupResult.IsFailure)
        {
            return groupResult.Error;
        }

        var group = groupResult.Value;
        var isLeaving = userId == memberUserId;
        if (!isLeaving && !IsAdmin(group, userId))
        {
            return GroupErrors.AdminOnly;
        }

        var member = group.Members.SingleOrDefault(m => m.UserId == memberUserId && m.IsActive);
        if (member is null)
        {
            return GroupErrors.MemberNotFound;
        }

        member.LeftAt = UtcNow;
        PromoteNewAdminIfNeeded(group);
        await unitOfWork.SaveChangesAsync(cancellationToken);
        return Result.Success();
    }

    private async Task<Result<Group>> GetGroupForMemberAsync(int userId, int groupId, CancellationToken cancellationToken)
    {
        var groupResult = await repository.GetWithMembersAsync(groupId, cancellationToken);
        if (groupResult.IsFailure)
        {
            return groupResult.Error;
        }

        return groupResult.Value.Members.Any(m => m.UserId == userId && m.IsActive)
            ? groupResult.Value
            : CommonErrors.NotGroupMember;
    }

    private static bool IsAdmin(Group group, int userId) =>
        group.Members.Any(m => m.UserId == userId && m.IsAdmin);

    /// <summary>A group always keeps an admin: when the last one leaves, the longest-standing member takes over.</summary>
    private static void PromoteNewAdminIfNeeded(Group group)
    {
        var activeMembers = group.Members.Where(m => m.IsActive).ToList();
        if (activeMembers.Count == 0 || activeMembers.Any(m => m.Role == GroupRole.Admin))
        {
            return;
        }

        activeMembers.MinBy(m => m.JoinedAt)!.Role = GroupRole.Admin;
    }

    private static GroupDetailsResponse ToDetails(Group group, int userId)
    {
        var activeMembers = group.Members.Where(m => m.IsActive).ToList();
        var myRole = activeMembers.Single(m => m.UserId == userId).Role;
        var members = activeMembers
            .OrderBy(m => m.JoinedAt)
            .Select(m => new GroupMemberResponse(m.UserId, m.User.Nickname, m.Role, m.JoinedAt))
            .ToList();

        return new GroupDetailsResponse(group.Id, group.Name, group.TimeZone, myRole, members);
    }
}
