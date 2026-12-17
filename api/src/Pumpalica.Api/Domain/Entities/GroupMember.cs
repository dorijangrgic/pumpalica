using Pumpalica.Api.Domain.Enums;

namespace Pumpalica.Api.Domain.Entities;

public class GroupMember
{
    public int GroupId { get; set; }
    public Group Group { get; set; } = null!;
    public int UserId { get; set; }
    public User User { get; set; } = null!;
    public GroupRole Role { get; set; }
    public DateTime JoinedAt { get; set; }
    public DateTime? LeftAt { get; set; }

    /// <summary>Challenge day (group calendar) of the last morning reminder push.</summary>
    public DateOnly? LastReminderOn { get; set; }

    /// <summary>Challenge day (group calendar) of the last evening "still time" push.</summary>
    public DateOnly? LastEveningReminderOn { get; set; }

    public bool IsActive => LeftAt is null;

    public bool IsAdmin => IsActive && Role == GroupRole.Admin;
}
