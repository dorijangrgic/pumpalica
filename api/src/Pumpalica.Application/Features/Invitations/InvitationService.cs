using System.Net;
using Pumpalica.Application.Abstractions;
using Pumpalica.Application.Common;
using Pumpalica.Domain.Common;
using Pumpalica.Domain.Entities;
using Pumpalica.Domain.Enums;
using Pumpalica.Domain.Rules;
using Microsoft.Extensions.Options;

namespace Pumpalica.Application.Features.Invitations;

public interface IInvitationService
{
    Task<Result<InvitationResponse>> InviteAsync(int userId, int groupId, CreateInvitationRequest request, CancellationToken cancellationToken);
    Task<Result<IReadOnlyList<InvitationResponse>>> GetPendingAsync(int userId, int groupId, CancellationToken cancellationToken);
    Task<Result<InvitationPreviewResponse>> PreviewAsync(string token, CancellationToken cancellationToken);
    Task<Result<AcceptInvitationResponse>> AcceptAsync(int userId, string token, CancellationToken cancellationToken);
}

internal sealed class InvitationService(
    IInvitationRepository repository,
    IUnitOfWork unitOfWork,
    ISecureTokenGenerator tokenGenerator,
    IEmailSender emailSender,
    INotificationPublisher notifications,
    IOptions<AppOptions> appOptions,
    IOptions<GameRules> gameRules,
    TimeProvider timeProvider) : IInvitationService
{
    private readonly AppOptions _app = appOptions.Value;
    private readonly GameRules _rules = gameRules.Value;

    private DateTime UtcNow => timeProvider.GetUtcNow().UtcDateTime;

    public async Task<Result<InvitationResponse>> InviteAsync(int userId, int groupId, CreateInvitationRequest request, CancellationToken cancellationToken)
    {
        var groupResult = await repository.GetGroupWithMembersAsync(groupId, cancellationToken);
        if (groupResult.IsFailure)
        {
            return groupResult.Error;
        }

        var group = groupResult.Value;
        var activeMembers = group.Members.Where(m => m.IsActive).ToList();
        var inviter = activeMembers.SingleOrDefault(m => m.UserId == userId);
        if (inviter is null)
        {
            return CommonErrors.NotGroupMember;
        }

        var email = Text.NormalizeEmail(request.Email);
        if (activeMembers.Any(m => m.User.Email == email))
        {
            return InvitationErrors.AlreadyMember;
        }

        if (activeMembers.Count >= _rules.MaxGroupMembers)
        {
            return InvitationErrors.GroupFull;
        }

        await RevokePendingInvitationsAsync(groupId, email, cancellationToken);

        var token = tokenGenerator.Generate();
        var invitation = new Invitation
        {
            GroupId = groupId,
            Email = email,
            TokenHash = token.Hash,
            InvitedById = userId,
            CreatedAt = UtcNow,
            ExpiresAt = UtcNow.AddDays(_rules.InvitationValidDays)
        };
        repository.Add(invitation);
        await unitOfWork.SaveChangesAsync(cancellationToken);

        var link = $"{_app.FrontendBaseUrl}/pozivnica/{Uri.EscapeDataString(token.Value)}";
        await emailSender.SendAsync(InvitationEmail(email, inviter.User.Nickname, group.Name, link), cancellationToken);

        return new InvitationResponse(invitation.Id, email, inviter.User.Nickname, invitation.CreatedAt, invitation.ExpiresAt);
    }

    public async Task<Result<IReadOnlyList<InvitationResponse>>> GetPendingAsync(int userId, int groupId, CancellationToken cancellationToken)
    {
        var groupResult = await repository.GetGroupWithMembersAsync(groupId, cancellationToken);
        if (groupResult.IsFailure)
        {
            return groupResult.Error;
        }

        if (!groupResult.Value.Members.Any(m => m.UserId == userId && m.IsActive))
        {
            return CommonErrors.NotGroupMember;
        }

        var pending = await repository.GetPendingForGroupAsync(groupId, UtcNow, cancellationToken);
        IReadOnlyList<InvitationResponse> response = pending
            .Select(i => new InvitationResponse(i.Id, i.Email, i.InvitedBy.Nickname, i.CreatedAt, i.ExpiresAt))
            .ToList();
        return Result.Success(response);
    }

    public async Task<Result<InvitationPreviewResponse>> PreviewAsync(string token, CancellationToken cancellationToken)
    {
        var invitationResult = await GetPendingInvitationAsync(token, cancellationToken);
        if (invitationResult.IsFailure)
        {
            return invitationResult.Error;
        }

        var invitation = invitationResult.Value;
        var hasAccount = await repository.UserExistsAsync(invitation.Email, cancellationToken);
        return new InvitationPreviewResponse(invitation.Group.Name, invitation.InvitedBy.Nickname, invitation.Email, hasAccount, invitation.ExpiresAt);
    }

    public async Task<Result<AcceptInvitationResponse>> AcceptAsync(int userId, string token, CancellationToken cancellationToken)
    {
        var invitationResult = await GetPendingInvitationAsync(token, cancellationToken);
        if (invitationResult.IsFailure)
        {
            return invitationResult.Error;
        }

        var userResult = await repository.GetUserByIdAsync(userId, cancellationToken);
        if (userResult.IsFailure)
        {
            return userResult.Error;
        }

        var invitation = invitationResult.Value;
        var user = userResult.Value;
        if (user.Email != invitation.Email)
        {
            return InvitationErrors.WrongAccount;
        }

        var groupResult = await repository.GetGroupWithMembersAsync(invitation.GroupId, cancellationToken);
        if (groupResult.IsFailure)
        {
            return groupResult.Error;
        }

        var group = groupResult.Value;
        var joinResult = Join(group, userId);
        if (joinResult.IsFailure)
        {
            return joinResult.Error;
        }

        invitation.AcceptedAt = UtcNow;
        user.EmailConfirmed = true; // the invitation link proves the user owns this e-mail
        await unitOfWork.SaveChangesAsync(cancellationToken);

        var otherMembers = group.Members.Where(m => m.IsActive && m.UserId != userId).Select(m => m.UserId).ToList();
        await notifications.PublishAsync(otherMembers, Notifications.MemberJoined(group.Id, user.Nickname), cancellationToken);

        return new AcceptInvitationResponse(group.Id, group.Name);
    }

    private Result Join(Group group, int userId)
    {
        var existing = group.Members.SingleOrDefault(m => m.UserId == userId);
        if (existing is { IsActive: true })
        {
            return Result.Success();
        }

        if (group.Members.Count(m => m.IsActive) >= _rules.MaxGroupMembers)
        {
            return InvitationErrors.GroupFull;
        }

        if (existing is not null)
        {
            existing.LeftAt = null;
            existing.Role = GroupRole.Member;
            existing.JoinedAt = UtcNow;
            return Result.Success();
        }

        group.Members.Add(new GroupMember { UserId = userId, Role = GroupRole.Member, JoinedAt = UtcNow });
        return Result.Success();
    }

    private async Task<Result<Invitation>> GetPendingInvitationAsync(string token, CancellationToken cancellationToken)
    {
        var invitationResult = await repository.GetByTokenHashAsync(tokenGenerator.Hash(token), cancellationToken);
        if (invitationResult.IsFailure || !invitationResult.Value.IsPending(UtcNow))
        {
            return InvitationErrors.NotFound;
        }

        return invitationResult.Value;
    }

    private async Task RevokePendingInvitationsAsync(int groupId, string email, CancellationToken cancellationToken)
    {
        var pending = await repository.GetPendingForGroupAsync(groupId, UtcNow, cancellationToken);
        foreach (var invitation in pending.Where(i => i.Email == email))
        {
            invitation.RevokedAt = UtcNow;
        }
    }

    private static EmailMessage InvitationEmail(string to, string inviter, string groupName, string link) => new(
        to,
        $"{inviter} te poziva u grupu {groupName}",
        $"<p>{WebUtility.HtmlEncode(inviter)} te poziva u Pumpalica grupu <b>{WebUtility.HtmlEncode(groupName)}</b>.</p><p><a href=\"{link}\">Pridruži se</a> (link vrijedi 7 dana).</p>",
        $"{inviter} te poziva u Pumpalica grupu {groupName}. Pridruži se: {link}");
}
