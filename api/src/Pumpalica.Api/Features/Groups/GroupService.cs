using Pumpalica.Api.Common.Abstractions;
using Pumpalica.Api.Common;
using Pumpalica.Api.Domain.Common;
using Pumpalica.Api.Domain.Entities;
using Pumpalica.Api.Domain.Enums;
using Pumpalica.Api.Domain.Rules;
using Pumpalica.Api.Features.Invitations;
using Microsoft.Extensions.Options;

namespace Pumpalica.Api.Features.Groups;

public interface IGroupService
{
    Task<Result<GroupDetailsResponse>> CreateAsync(int userId, CreateGroupRequest request, CancellationToken cancellationToken);
    Task<Result<IReadOnlyList<GroupSummaryResponse>>> GetMineAsync(int userId, CancellationToken cancellationToken);
    Task<Result<GroupDetailsResponse>> GetAsync(int userId, int groupId, CancellationToken cancellationToken);
    Task<Result<GroupDetailsResponse>> UpdateAsync(int userId, int groupId, UpdateGroupRequest request, CancellationToken cancellationToken);
    Task<Result<GroupDetailsResponse>> AddMembersAsync(int userId, int groupId, AddMembersRequest request, CancellationToken cancellationToken);
    Task<Result> RemoveMemberAsync(int userId, int groupId, int memberUserId, CancellationToken cancellationToken);
    Task<Result> DeleteAsync(int userId, int groupId, CancellationToken cancellationToken);
}

internal sealed class GroupService(
    IGroupRepository repository,
    IInvitationService invitations,
    INotificationPublisher notifications,
    IVideoStorage videoStorage,
    IUnitOfWork unitOfWork,
    IOptions<GameRules> gameRules,
    ILogger<GroupService> logger,
    TimeProvider timeProvider) : IGroupService
{
    private readonly GameRules _rules = gameRules.Value;

    private DateTime UtcNow => timeProvider.GetUtcNow().UtcDateTime;

    public async Task<Result<GroupDetailsResponse>> CreateAsync(int userId, CreateGroupRequest request, CancellationToken cancellationToken)
    {
        var usersResult = await FindUsersAsync(request.Usernames ?? [], exceptUserId: userId, cancellationToken);
        if (usersResult.IsFailure)
        {
            return usersResult.Error;
        }

        var users = usersResult.Value;
        if (1 + users.Count > _rules.MaxGroupMembers)
        {
            return GroupErrors.GroupFull;
        }

        var group = new Group
        {
            Name = request.Name.Trim(),
            TimeZone = request.TimeZone ?? TimeZones.Default,
            CreatedById = userId,
            CreatedAt = UtcNow,
            Members = [new GroupMember { UserId = userId, Role = GroupRole.Admin, JoinedAt = UtcNow }]
        };
        foreach (var user in users)
        {
            group.Members.Add(new GroupMember { UserId = user.Id, Role = GroupRole.Member, JoinedAt = UtcNow });
        }

        repository.Add(group);
        await unitOfWork.SaveChangesAsync(cancellationToken);

        var details = await GetAsync(userId, group.Id, cancellationToken);
        if (details.IsSuccess)
        {
            await NotifyAddedAsync(details.Value, userId, users, cancellationToken);
        }

        await SendInvitationsAsync(userId, group.Id, request.InviteEmails ?? [], cancellationToken);
        return details;
    }

    public async Task<Result<GroupDetailsResponse>> AddMembersAsync(int userId, int groupId, AddMembersRequest request, CancellationToken cancellationToken)
    {
        var groupResult = await GetGroupForMemberAsync(userId, groupId, cancellationToken);
        if (groupResult.IsFailure)
        {
            return groupResult.Error;
        }

        var group = groupResult.Value;
        var usersResult = await FindUsersAsync(request.Usernames, exceptUserId: userId, cancellationToken);
        if (usersResult.IsFailure)
        {
            return usersResult.Error;
        }

        var newUsers = usersResult.Value
            .Where(u => !group.Members.Any(m => m.UserId == u.Id && m.IsActive))
            .ToList();
        if (group.Members.Count(m => m.IsActive) + newUsers.Count > _rules.MaxGroupMembers)
        {
            return GroupErrors.GroupFull;
        }

        foreach (var user in newUsers)
        {
            var previous = group.Members.SingleOrDefault(m => m.UserId == user.Id);
            if (previous is null)
            {
                group.Members.Add(new GroupMember { UserId = user.Id, User = user, Role = GroupRole.Member, JoinedAt = UtcNow });
                continue;
            }

            previous.LeftAt = null;
            previous.Role = GroupRole.Member;
            previous.JoinedAt = UtcNow;
        }

        await unitOfWork.SaveChangesAsync(cancellationToken);

        var details = ToDetails(group, userId);
        await NotifyAddedAsync(details, userId, newUsers, cancellationToken);
        return details;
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

    /// <summary>
    /// Deletes the group with everything in it (weeks, videos, votes, points, invitations). Admin only; the other
    /// members get a push. Videos are removed from storage after the database, and a failure there is only logged.
    /// </summary>
    public async Task<Result> DeleteAsync(int userId, int groupId, CancellationToken cancellationToken)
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

        var deletedBy = group.Members.Single(m => m.UserId == userId).User.Username;
        var otherMembers = group.Members.Where(m => m.IsActive && m.UserId != userId).Select(m => m.UserId).ToList();
        var videoIds = await repository.GetVideoIdsAsync(groupId, cancellationToken);

        await repository.RemoveAsync(group, cancellationToken);
        await unitOfWork.SaveChangesAsync(cancellationToken);

        foreach (var videoId in videoIds)
        {
            try
            {
                await videoStorage.DeleteAsync(videoId, CancellationToken.None);
            }
            catch (Exception ex)
            {
                logger.LogWarning(ex, "Video {VideoId} of deleted group {GroupId} was not removed", videoId, groupId);
            }
        }

        if (otherMembers.Count > 0)
        {
            await notifications.PublishAsync(otherMembers, Notifications.GroupDeleted(groupId, group.Name, deletedBy), cancellationToken);
        }

        return Result.Success();
    }

    /// <summary>Looks up every username; fails if any of them does not exist. The caller is left out.</summary>
    private async Task<Result<IReadOnlyList<User>>> FindUsersAsync(IReadOnlyList<string> usernames, int exceptUserId, CancellationToken cancellationToken)
    {
        var wanted = usernames.Select(Text.NormalizeUsername).Where(u => u.Length > 0)
            .Distinct(StringComparer.OrdinalIgnoreCase).ToList();
        if (wanted.Count == 0)
        {
            return Result.Success<IReadOnlyList<User>>([]);
        }

        var found = await repository.GetUsersByUsernamesAsync(wanted, cancellationToken);
        var missing = wanted.Where(w => !found.Any(u => string.Equals(u.Username, w, StringComparison.OrdinalIgnoreCase))).ToList();
        if (missing.Count > 0)
        {
            return GroupErrors.UnknownUsernames(missing);
        }

        IReadOnlyList<User> users = found.Where(u => u.Id != exceptUserId).ToList();
        return Result.Success(users);
    }

    private async Task NotifyAddedAsync(GroupDetailsResponse group, int addedById, IReadOnlyList<User> added, CancellationToken cancellationToken)
    {
        if (added.Count == 0)
        {
            return;
        }

        var addedBy = group.Members.Single(m => m.UserId == addedById).Username;
        await notifications.PublishAsync(added.Select(u => u.Id).ToList(), Notifications.AddedToGroup(group.Id, group.Name, addedBy), cancellationToken);
    }

    /// <summary>
    /// The group already exists at this point, so a failed invitation (e.g. the e-mail of someone already in the
    /// group) is logged and skipped instead of failing the whole request.
    /// </summary>
    private async Task SendInvitationsAsync(int userId, int groupId, IReadOnlyList<string> emails, CancellationToken cancellationToken)
    {
        foreach (var email in emails.Select(Text.NormalizeEmail).Distinct())
        {
            var result = await invitations.InviteAsync(userId, groupId, new CreateInvitationRequest(email), cancellationToken);
            if (result.IsFailure)
            {
                logger.LogInformation("Invitation to group {GroupId} skipped: {Code}", groupId, result.Error.Code);
            }
        }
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
            .Select(m => new GroupMemberResponse(m.UserId, m.User.Username, m.Role, m.JoinedAt))
            .ToList();

        return new GroupDetailsResponse(group.Id, group.Name, group.TimeZone, myRole, members);
    }
}
