using Pumpalica.Api.Domain.Entities;
using Pumpalica.Api.Domain.Enums;

namespace Pumpalica.Api.Domain.Rules;

public static class SubmissionRules
{
    /// <summary>The AI suggestion: pass when the counted result reaches the target.</summary>
    public static Verdict? AiVerdict(Challenge challenge, int? aiResult)
    {
        if (aiResult is null || !ExerciseCatalog.Get(challenge.ExerciseType).SupportsAi)
        {
            return null;
        }

        return aiResult >= challenge.Target ? Verdict.Pass : Verdict.Fail;
    }

    /// <summary>
    /// Group majority decides. On a tie or with no votes the AI suggestion stands,
    /// and without an AI suggestion the group is trusted (pass).
    /// </summary>
    public static Verdict FinalVerdict(int passVotes, int failVotes, Verdict? aiVerdict)
    {
        if (passVotes > failVotes)
        {
            return Verdict.Pass;
        }

        if (failVotes > passVotes)
        {
            return Verdict.Fail;
        }

        return aiVerdict ?? Verdict.Pass;
    }

    /// <summary>Voting on a day stays open for the voting window after the day ends.</summary>
    public static DateTime VotingClosesAt(Challenge challenge, GameRules rules) =>
        challenge.EndsAt.AddHours(rules.VotingWindowHours);

    /// <summary>A week finishes once voting on its last day has closed.</summary>
    public static DateTime WeekFinishesAt(Week week, GameRules rules) =>
        week.EndsAt.AddHours(rules.VotingWindowHours);
}
