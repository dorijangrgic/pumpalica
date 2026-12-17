using Pumpalica.Api.Domain.Common;

namespace Pumpalica.Api.Domain.Entities;

public class User
{
    private User()
    {
    }

    public static User Create(string email, string username, string passwordHash, string timeZone, DateTime createdAt) => new()
    {
        Email = email,
        Username = username,
        PasswordHash = passwordHash,
        TimeZone = timeZone,
        CreatedAt = createdAt
    };

    public int Id { get; set; }
    public string Email { get; set; } = string.Empty;
    public string Username { get; set; } = string.Empty;
    public string PasswordHash { get; set; } = string.Empty;
    public bool EmailConfirmed { get; set; }
    public string TimeZone { get; set; } = TimeZones.Default;
    public TimeOnly ReminderTime { get; set; } = new(8, 0);
    public DateTime CreatedAt { get; set; }
}
