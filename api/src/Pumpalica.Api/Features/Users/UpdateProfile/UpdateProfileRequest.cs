namespace Pumpalica.Api.Features.Users.UpdateProfile;

public sealed record UpdateProfileRequest(string? Username, string? TimeZone, TimeOnly? ReminderTime);
