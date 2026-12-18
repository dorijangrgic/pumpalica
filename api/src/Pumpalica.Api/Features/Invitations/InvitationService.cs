using Microsoft.Extensions.Options;
using Pumpalica.Api.Application;
using Pumpalica.Api.Application.Email;
using Pumpalica.Api.Application.Identity;
using Pumpalica.Api.Application.Memberships;
using Pumpalica.Api.Application.Notifications;
using Pumpalica.Api.Application.Persistence;
using Pumpalica.Api.Application.Security;
using Pumpalica.Api.Application.Validation;
using Pumpalica.Api.Domain.Common;
using Pumpalica.Api.Domain.Entities;
using Pumpalica.Api.Domain.Enums;
using Pumpalica.Api.Domain.Rules;
using Pumpalica.Api.Features.Invitations.Accept;
using Pumpalica.Api.Features.Invitations.Invite;
using Pumpalica.Api.Features.Invitations.Preview;
using Pumpalica.Api.Features.Invitations.Shared;

namespace Pumpalica.Api.Features.Invitations;

internal sealed class InvitationService(
    IInvitationRepository repository,
    IUnitOfWork unitOfWork,
    ISecureTokenGenerator tokenGenerator,
    IEmailSender emailSender,
    INotificationPublisher notifications,
    ICurrentUser currentUser,
    IOptions<AppOptions> appOptions,
    IOptions<GameRules> gameRules,
    TimeProvider timeProvider) : IInvitationService
{
    private readonly AppOptions _app = appOptions.Value;
    private readonly GameRules _rules = gameRules.Value;

    private DateTime UtcNow => timeProvider.GetUtcNow().UtcDateTime;

    public async Task<Result<InvitationResponse>> InviteAsync(int groupId, CreateInvitationRequest request, CancellationToken cancellationToken)
    {
        var group = await repository.GetGroupWithMembersAsync(groupId, cancellationToken);
        if (group is null)
        {
            return MembershipErrors.GroupNotFound;
        }

        var activeMembers = group.Members.Where(m => m.IsActive).ToList();
        var inviter = activeMembers.SingleOrDefault(m => m.UserId == currentUser.Id);
        if (inviter is null)
        {
            return MembershipErrors.NotGroupMember;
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
        var invitation = Invitation.Create(groupId, email, token.Hash, inviter.UserId, UtcNow, UtcNow.AddDays(_rules.InvitationValidDays));
        repository.Add(invitation);
        await unitOfWork.SaveChangesAsync(cancellationToken);

        var link = $"{_app.FrontendBaseUrl}/pozivnica/{Uri.EscapeDataString(token.Value)}";
        await emailSender.SendAsync(InvitationEmails.Invitation(email, inviter.User.Username, group.Name, link), cancellationToken);

        return InvitationResponse.From(invitation, inviter.User.Username);
    }

    public async Task<Result<IReadOnlyList<InvitationResponse>>> GetPendingAsync(int groupId, CancellationToken cancellationToken)
    {
        var group = await repository.GetGroupWithMembersAsync(groupId, cancellationToken);
        if (group is null)
        {
            return MembershipErrors.GroupNotFound;
        }

        if (!group.Members.Any(m => m.UserId == currentUser.Id && m.IsActive))
        {
            return MembershipErrors.NotGroupMember;
        }

        var pending = await repository.GetPendingForGroupReadOnlyAsync(groupId, UtcNow, cancellationToken);
        return Result.Success<IReadOnlyList<InvitationResponse>>(pending.Select(InvitationResponse.From).ToList());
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
        return InvitationPreviewResponse.From(invitation, hasAccount);
    }

    public async Task<Result<AcceptInvitationResponse>> AcceptAsync(string token, CancellationToken cancellationToken)
    {
        var invitationResult = await GetPendingInvitationAsync(token, cancellationToken);
        if (invitationResult.IsFailure)
        {
            return invitationResult.Error;
        }

        var user = await repository.GetUserByIdAsync(currentUser.Id, cancellationToken);
        if (user is null)
        {
            return UserErrors.UserNotFound;
        }

        var invitation = invitationResult.Value;
        if (user.Email != invitation.Email)
        {
            return InvitationErrors.WrongAccount;
        }

        var group = await repository.GetGroupWithMembersAsync(invitation.GroupId, cancellationToken);
        if (group is null)
        {
            return MembershipErrors.GroupNotFound;
        }

        var joinResult = Join(group, user.Id);
        if (joinResult.IsFailure)
        {
            return joinResult.Error;
        }

        invitation.AcceptedAt = UtcNow;
        user.EmailConfirmed = true; // the invitation link proves the user owns this e-mail
        await unitOfWork.SaveChangesAsync(cancellationToken);

        var otherMembers = group.Members.Where(m => m.IsActive && m.UserId != user.Id).Select(m => m.UserId).ToList();
        await notifications.PublishAsync(otherMembers, NotificationTexts.MemberJoined(group.Id, user.Username), cancellationToken);

        return AcceptInvitationResponse.From(group);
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
            existing.Rejoin(UtcNow);
            return Result.Success();
        }

        group.Members.Add(GroupMember.Create(userId, GroupRole.Member, UtcNow));
        return Result.Success();
    }

    private async Task<Result<Invitation>> GetPendingInvitationAsync(string token, CancellationToken cancellationToken)
    {
        var invitation = await repository.GetByTokenHashAsync(tokenGenerator.Hash(token), cancellationToken);
        if (invitation is null || !invitation.IsPending(UtcNow))
        {
            return InvitationErrors.NotFound;
        }

        return invitation;
    }

    private async Task RevokePendingInvitationsAsync(int groupId, string email, CancellationToken cancellationToken)
    {
        var pending = await repository.GetPendingForGroupAsync(groupId, UtcNow, cancellationToken);
        foreach (var invitation in pending.Where(i => i.Email == email))
        {
            invitation.RevokedAt = UtcNow;
        }
    }
}
