using Pumpalica.Api.Domain.Enums;

namespace Pumpalica.Api.Domain.Entities;

/// <summary>A single award of points. Every leaderboard is a SUM over these rows.</summary>
public class Point
{
    private Point()
    {
    }

    public static Point Create(
        int userId, int groupId, int weekId, int? submissionId, DateTime earnedAt, int amount, PointReason reason, DateTime createdAt) => new()
    {
        UserId = userId,
        GroupId = groupId,
        WeekId = weekId,
        SubmissionId = submissionId,
        EarnedAt = earnedAt,
        Amount = amount,
        Reason = reason,
        CreatedAt = createdAt
    };

    public int Id { get; set; }
    public int UserId { get; set; }
    public User User { get; set; } = null!;
    public int GroupId { get; set; }
    public int WeekId { get; set; }
    public int? SubmissionId { get; set; }
    /// <summary>When the points were earned (UTC): the start of the challenge day, or the end of the week for bonuses.</summary>
    public DateTime EarnedAt { get; set; }
    public int Amount { get; set; }
    public PointReason Reason { get; set; }
    public DateTime CreatedAt { get; set; }
}
