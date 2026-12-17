using FluentValidation;
using Pumpalica.Application.Features.Auth;
using Pumpalica.Domain.Common;

namespace Pumpalica.Application.Features.Users;

public sealed record UserProfileResponse(
    int Id,
    string Email,
    string Nickname,
    bool EmailConfirmed,
    string TimeZone,
    TimeOnly ReminderTime);

public sealed record UpdateProfileRequest(string? Nickname, string? TimeZone, TimeOnly? ReminderTime);

public sealed class UpdateProfileRequestValidator : AbstractValidator<UpdateProfileRequest>
{
    public UpdateProfileRequestValidator()
    {
        RuleFor(x => x.Nickname!).ValidNickname().When(x => x.Nickname is not null);
        RuleFor(x => x.TimeZone)
            .Must(TimeZones.IsValid).When(x => x.TimeZone is not null)
            .WithMessage("Nepoznata vremenska zona.");
    }
}
