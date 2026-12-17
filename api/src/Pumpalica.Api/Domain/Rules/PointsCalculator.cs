using Pumpalica.Api.Domain.Entities;
using Pumpalica.Api.Domain.Enums;

namespace Pumpalica.Api.Domain.Rules;

public static class PointsCalculator
{
    public static IEnumerable<(int Amount, PointReason Reason)> ForPassedSubmission(Submission submission, ScoringRules rules)
    {
        yield return (rules.PassPoints, PointReason.Pass);

        var overTarget = submission.AiResult is { } result
            && result >= submission.Challenge.Target * rules.OverTargetRatio;

        if (overTarget && rules.OverTargetBonusPoints > 0)
        {
            yield return (rules.OverTargetBonusPoints, PointReason.OverTargetBonus);
        }
    }

    public static int ForVotes(int votesCast, ScoringRules rules) =>
        Math.Min(votesCast * rules.PointsPerVote, rules.MaxVotePointsPerWeek);

    public static bool IsPerfectWeek(int passedDays) => passedDays >= Week.Days;
}
