using Pumpalica.Api.Domain.Enums;

namespace Pumpalica.Api.Domain.Entities;

public class GroupMember
{
    private GroupMember()
    {
    }

    /// <summary>A membership of the group it is added to (the group id comes from that group).</summary>
    public static GroupMember Create(int userId, GroupRole role, DateTime joinedAt) => new()
    {
        UserId = userId,
        Role = role,
        JoinedAt = joinedAt
    };

    /// <summary>Brings back a member who left, as a plain member.</summary>
    public void Rejoin(DateTime joinedAt)
    {
        LeftAt = null;
        Role = GroupRole.Member;
        JoinedAt = joinedAt;
    }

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
