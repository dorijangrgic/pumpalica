using FluentValidation;
using Pumpalica.Domain.Common;
using Pumpalica.Domain.Enums;

namespace Pumpalica.Application.Features.Groups;

public sealed record CreateGroupRequest(string Name, string? TimeZone);

public sealed record UpdateGroupRequest(string? Name, string? TimeZone);

public sealed record GroupSummaryResponse(int Id, string Name, string TimeZone, GroupRole MyRole, int MemberCount);

public sealed record GroupMemberResponse(int UserId, string Nickname, GroupRole Role, DateTime JoinedAt);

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
