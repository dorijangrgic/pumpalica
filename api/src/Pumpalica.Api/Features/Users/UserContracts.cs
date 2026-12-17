using FluentValidation;
using Pumpalica.Api.Domain.Common;
using Pumpalica.Api.Features.Auth;

namespace Pumpalica.Api.Features.Users;

public sealed record UserProfileResponse(
    int Id,
    string Email,
    string Username,
    bool EmailConfirmed,
    string TimeZone,
    TimeOnly ReminderTime);

/// <summary>Public view of another user, e.g. to check a username before adding them to a group.</summary>
public sealed record UserLookupResponse(int Id, string Username);

public sealed record UpdateProfileRequest(string? Username, string? TimeZone, TimeOnly? ReminderTime);

public sealed class UpdateProfileRequestValidator : AbstractValidator<UpdateProfileRequest>
{
    public UpdateProfileRequestValidator()
    {
        RuleFor(x => x.Username!).ValidUsername().When(x => x.Username is not null);
        RuleFor(x => x.TimeZone)
            .Must(TimeZones.IsValid).When(x => x.TimeZone is not null)
            .WithMessage("Nepoznata vremenska zona.");
    }
}
