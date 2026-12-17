using FluentValidation;
using Pumpalica.Api.Domain.Common;
using Pumpalica.Api.Domain.Enums;
using Pumpalica.Api.Features.Auth;

namespace Pumpalica.Api.Features.Groups;

/// <summary>
/// A new group, optionally with existing users added right away (by username) and/or invitations sent
/// by e-mail to people who join later.
/// </summary>
public sealed record CreateGroupRequest(
    string Name,
    string? TimeZone,
    IReadOnlyList<string>? Usernames = null,
    IReadOnlyList<string>? InviteEmails = null);

/// <summary>Adds existing users to a group by username.</summary>
public sealed record AddMembersRequest(IReadOnlyList<string> Usernames);

public sealed record UpdateGroupRequest(string? Name, string? TimeZone);

public sealed record GroupSummaryResponse(int Id, string Name, string TimeZone, GroupRole MyRole, int MemberCount);

public sealed record GroupMemberResponse(int UserId, string Username, GroupRole Role, DateTime JoinedAt);

public sealed record GroupDetailsResponse(
    int Id,
    string Name,
    string TimeZone,
    GroupRole MyRole,
    IReadOnlyList<GroupMemberResponse> Members);

public sealed class CreateGroupRequestValidator : AbstractValidator<CreateGroupRequest>
{
    public CreateGroupRequestValidator()
    {
        RuleFor(x => x.Name).NotEmpty().MaximumLength(60);
        RuleFor(x => x.TimeZone)
            .Must(TimeZones.IsValid).When(x => x.TimeZone is not null)
            .WithMessage("Nepoznata vremenska zona.");
        RuleFor(x => x.Usernames).Must(u => u!.Count <= MaxPerRequest).When(x => x.Usernames is not null)
            .WithMessage($"Najviše {MaxPerRequest} korisnika odjednom.");
        RuleForEach(x => x.Usernames).NotEmpty().MaximumLength(UsernameRules.MaxLength);
        RuleFor(x => x.InviteEmails).Must(e => e!.Count <= MaxPerRequest).When(x => x.InviteEmails is not null)
            .WithMessage($"Najviše {MaxPerRequest} pozivnica odjednom.");
        RuleForEach(x => x.InviteEmails).NotEmpty().EmailAddress().MaximumLength(256);
    }

    public const int MaxPerRequest = 20;
}

public sealed class AddMembersRequestValidator : AbstractValidator<AddMembersRequest>
{
    public AddMembersRequestValidator()
    {
        RuleFor(x => x.Usernames).NotEmpty().Must(u => u.Count <= CreateGroupRequestValidator.MaxPerRequest)
            .WithMessage($"Najviše {CreateGroupRequestValidator.MaxPerRequest} korisnika odjednom.");
        RuleForEach(x => x.Usernames).NotEmpty().MaximumLength(UsernameRules.MaxLength);
    }
}

public sealed class UpdateGroupRequestValidator : AbstractValidator<UpdateGroupRequest>
{
    public UpdateGroupRequestValidator()
    {
        RuleFor(x => x.Name).NotEmpty().MaximumLength(60).When(x => x.Name is not null);
        RuleFor(x => x.TimeZone)
            .Must(TimeZones.IsValid).When(x => x.TimeZone is not null)
            .WithMessage("Nepoznata vremenska zona.");
    }
}
