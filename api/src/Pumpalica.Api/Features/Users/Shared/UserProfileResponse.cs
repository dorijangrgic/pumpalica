using Pumpalica.Api.Domain.Entities;

namespace Pumpalica.Api.Features.Users.Shared;

public sealed record UserProfileResponse(
    int Id,
    string Email,
    string Username,
    bool EmailConfirmed,
    string TimeZone,
    TimeOnly ReminderTime)
{
    public static UserProfileResponse From(User user) =>
        new(user.Id, user.Email, user.Username, user.EmailConfirmed, user.TimeZone, user.ReminderTime);
}
