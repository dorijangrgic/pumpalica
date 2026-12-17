namespace Pumpalica.Api.Domain.Rules;

/// <summary>
/// All tunable game rules in one place. Bound from the "GameRules" configuration section,
/// so scoring and limits can change without touching code.
/// </summary>
public sealed class GameRules
{
    public const string SectionName = "GameRules";

    public int MaxGroupMembers { get; set; } = 20;
    public int InvitationValidDays { get; set; } = 7;
    public int VotingWindowHours { get; set; } = 24;

    /// <summary>Local time (user's zone) of the evening push to members who have not done today's challenge.</summary>
    public TimeOnly EveningReminderTime { get; set; } = new(20, 0);
    public ScoringRules Scoring { get; set; } = new();
}

public sealed class ScoringRules
{
    public int PassPoints { get; set; } = 10;
    public int OverTargetBonusPoints { get; set; } = 2;
    public double OverTargetRatio { get; set; } = 1.2;
    public int PerfectWeekBonusPoints { get; set; } = 15;
    public int PointsPerVote { get; set; } = 1;
    public int MaxVotePointsPerWeek { get; set; } = 5;
}
