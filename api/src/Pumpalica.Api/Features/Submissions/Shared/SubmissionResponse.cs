using Pumpalica.Api.Domain.Entities;
using Pumpalica.Api.Domain.Enums;

namespace Pumpalica.Api.Features.Submissions.Shared;

public sealed record SubmissionResponse(
    int Id,
    int ChallengeId,
    int UserId,
    string Username,
    DateTime ChallengeStartsAt,
    string Title,
    int Target,
    ExerciseUnit Unit,
    SubmissionStatus Status,
    DateTime? SubmittedAt,
    int? AiResult,
    Verdict? AiVerdict,
    Verdict? FinalVerdict,
    int PassVotes,
    int FailVotes,
    bool? MyVote,
    DateTime VotingClosesAt)
{
    /// <summary>The submission as seen by <paramref name="viewerId"/>; needs its user, votes and challenge loaded.</summary>
    public static SubmissionResponse From(Submission submission, int viewerId, DateTime votingClosesAt)
    {
        var challenge = submission.Challenge;
        return new SubmissionResponse(
            submission.Id,
            challenge.Id,
            submission.UserId,
            submission.User.Username,
            challenge.StartsAt,
            challenge.Title,
            challenge.Target,
            challenge.Unit,
            submission.Status,
            submission.SubmittedAt,
            submission.AiResult,
            submission.AiVerdict,
            submission.FinalVerdict,
            submission.Votes.Count(v => v.IsPass),
            submission.Votes.Count(v => !v.IsPass),
            submission.Votes.SingleOrDefault(v => v.VoterId == viewerId)?.IsPass,
            votingClosesAt);
    }
}
