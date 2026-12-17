using FluentValidation;

namespace Pumpalica.Application.Features.Invitations;

public sealed record CreateInvitationRequest(string Email);

public sealed record InvitationResponse(int Id, string Email, string InvitedBy, DateTime CreatedAt, DateTime ExpiresAt);

public sealed record InvitationPreviewResponse(
    string GroupName,
    string InvitedBy,
    string Email,
    bool HasAccount,
    DateTime ExpiresAt);

public sealed record AcceptInvitationResponse(int GroupId, string GroupName);

public sealed class CreateInvitationRequestValidator : AbstractValidator<CreateInvitationRequest>
{
    public CreateInvitationRequestValidator() => RuleFor(x => x.Email).NotEmpty().EmailAddress().MaximumLength(256);
}
