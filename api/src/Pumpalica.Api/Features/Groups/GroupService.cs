using Microsoft.Extensions.Options;
using Pumpalica.Api.Application.Identity;
using Pumpalica.Api.Application.Memberships;
using Pumpalica.Api.Application.Notifications;
using Pumpalica.Api.Application.Persistence;
using Pumpalica.Api.Application.Storage;
using Pumpalica.Api.Application.Validation;
using Pumpalica.Api.Domain.Common;
using Pumpalica.Api.Domain.Entities;
using Pumpalica.Api.Domain.Enums;
using Pumpalica.Api.Domain.Rules;
using Pumpalica.Api.Features.Groups.AddMembers;
using Pumpalica.Api.Features.Groups.Create;
using Pumpalica.Api.Features.Groups.GetMine;
using Pumpalica.Api.Features.Groups.Shared;
using Pumpalica.Api.Features.Groups.Update;
using Pumpalica.Api.Features.Invitations;
using Pumpalica.Api.Features.Invitations.Invite;

namespace Pumpalica.Api.Features.Groups;

internal sealed class GroupService(
    IGroupRepository repository,
    IInvitationService invitations,
    INotificationPublisher notifications,
    IVideoStorage videoStorage,
    IUnitOfWork unitOfWork,
    ICurrentUser currentUser,
    IOptions<GameRules> gameRules,
    ILogger<GroupService> logger,
    TimeProvider timeProvider) : IGroupService
{
    private readonly GameRules _rules = gameRules.Value;

    private DateTime UtcNow => timeProvider.GetUtcNow().UtcDateTime;

    public async Task<Result<GroupDetailsResponse>> CreateAsync(CreateGroupRequest request, CancellationToken cancellationToken)
    {
        var userId = currentUser.Id;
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

        var group = Group.Create(request.Name.Trim(), request.TimeZone ?? TimeZones.Default, userId, UtcNow);
        foreach (var user in users)
        {
            group.Members.Add(GroupMember.Create(user.Id, GroupRole.Member, UtcNow));
        }

        repository.Add(group);
        await unitOfWork.SaveChangesAsync(cancellationToken);

        var details = await GetAsync(group.Id, cancellationToken);
        if (details.IsSuccess)
        {
            await NotifyAddedAsync(details.Value, userId, users, cancellationToken);
        }

        await SendInvitationsAsync(group.Id, request.InviteEmails ?? [], cancellationToken);
        return details;
    }

    public async Task<Result<GroupDetailsResponse>> AddMembersAsync(int groupId, AddMembersRequest request, CancellationToken cancellationToken)
    {
        var userId = currentUser.Id;
        var loaded = await repository.GetWithMembersAsync(groupId, cancellationToken);
        var groupResult = EnsureMember(loaded, userId);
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
                var member = GroupMember.Create(user.Id, GroupRole.Member, UtcNow);
                member.User = user;
                group.Members.Add(member);
                continue;
            }

            previous.Rejoin(UtcNow);
        }

        await unitOfWork.SaveChangesAsync(cancellationToken);

        var details = GroupDetailsResponse.From(group, userId);
        await NotifyAddedAsync(details, userId, newUsers, cancellationToken);
        return details;
    }

    public async Task<Result<IReadOnlyList<GroupSummaryResponse>>> GetMineAsync(CancellationToken cancellationToken)
    {
        var memberships = await repository.GetMembershipsOfUserReadOnlyAsync(currentUser.Id, cancellationToken);
        var counts = await repository.CountActiveMembersAsync(memberships.Select(m => m.GroupId).ToList(), cancellationToken);

        IReadOnlyList<GroupSummaryResponse> groups = memberships
            .Select(m => GroupSummaryResponse.From(m, counts.GetValueOrDefault(m.GroupId)))
            .OrderBy(g => g.Name)
            .ToList();
        return Result.Success(groups);
    }

    public async Task<Result<GroupDetailsResponse>> GetAsync(int groupId, CancellationToken cancellationToken)
    {
        var groupResult = EnsureMember(await repository.GetWithMembersReadOnlyAsync(groupId, cancellationToken), currentUser.Id);
        return groupResult.IsSuccess ? GroupDetailsResponse.From(groupResult.Value, currentUser.Id) : groupResult.Error;
    }

    public async Task<Result<GroupDetailsResponse>> UpdateAsync(int groupId, UpdateGroupRequest request, CancellationToken cancellationToken)
    {
        var loaded = await repository.GetWithMembersAsync(groupId, cancellationToken);
        var groupResult = EnsureAdmin(loaded, currentUser.Id);
        if (groupResult.IsFailure)
        {
            return groupResult.Error;
        }

        var group = groupResult.Value;

        group.Name = request.Name?.Trim() ?? group.Name;
        group.TimeZone = request.TimeZone ?? group.TimeZone;
        await unitOfWork.SaveChangesAsync(cancellationToken);

        return GroupDetailsResponse.From(group, currentUser.Id);
    }

    public async Task<Result> RemoveMemberAsync(int groupId, int memberUserId, CancellationToken cancellationToken)
    {
        var userId = currentUser.Id;
        var loaded = await repository.GetWithMembersAsync(groupId, cancellationToken);
        var isLeaving = userId == memberUserId;
        var groupResult = isLeaving ? EnsureMember(loaded, userId) : EnsureAdmin(loaded, userId);
        if (groupResult.IsFailure)
        {
            return groupResult.Error;
        }

        var group = groupResult.Value;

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
    public async Task<Result> DeleteAsync(int groupId, CancellationToken cancellationToken)
    {
        var userId = currentUser.Id;
        var loaded = await repository.GetWithMembersAsync(groupId, cancellationToken);
        var groupResult = EnsureAdmin(loaded, userId);
        if (groupResult.IsFailure)
        {
            return groupResult.Error;
        }

        var group = groupResult.Value;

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
            await notifications.PublishAsync(otherMembers, NotificationTexts.GroupDeleted(groupId, group.Name, deletedBy), cancellationToken);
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
        await notifications.PublishAsync(added.Select(u => u.Id).ToList(), NotificationTexts.AddedToGroup(group.Id, group.Name, addedBy), cancellationToken);
    }

    /// <summary>
    /// The group already exists at this point, so a failed invitation (e.g. the e-mail of someone already in the
    /// group) is logged and skipped instead of failing the whole request.
    /// </summary>
    private async Task SendInvitationsAsync(int groupId, IReadOnlyList<string> emails, CancellationToken cancellationToken)
    {
        foreach (var email in emails.Select(Text.NormalizeEmail).Distinct())
        {
            var result = await invitations.InviteAsync(groupId, new CreateInvitationRequest(email), cancellationToken);
            if (result.IsFailure)
            {
                logger.LogInformation("Invitation to group {GroupId} skipped: {Code}", groupId, result.Error.Code);
            }
        }
    }

    /// <summary>The group, if it exists and the user is one of its active members.</summary>
    private static Result<Group> EnsureMember(Group? group, int userId)
    {
        if (group is null)
        {
            return MembershipErrors.GroupNotFound;
        }

        return group.Members.Any(m => m.UserId == userId && m.IsActive) ? group : MembershipErrors.NotGroupMember;
    }

    /// <summary>The group, if it exists and the user is one of its admins.</summary>
    private static Result<Group> EnsureAdmin(Group? group, int userId)
    {
        var groupResult = EnsureMember(group, userId);
        if (groupResult.IsFailure)
        {
            return groupResult;
        }

        return groupResult.Value.Members.Any(m => m.UserId == userId && m.IsAdmin) ? groupResult : GroupErrors.AdminOnly;
    }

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
}
