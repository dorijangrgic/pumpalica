using Pumpalica.Api.Domain.Entities;
using Pumpalica.Api.Domain.Enums;

namespace Pumpalica.Api.Features.Weeks.Shared;

public sealed record ChallengeResponse(
    int Id,
    int DayIndex,
    DateTime StartsAt,
    DateTime EndsAt,
    ExerciseType ExerciseType,
    string Title,
    int Target,
    ExerciseUnit Unit,
    MySubmissionResponse? MySubmission)
{
    /// <param name="mine">The caller's submission for this day, if any.</param>
    public static ChallengeResponse From(Challenge challenge, Submission? mine) => new(
        challenge.Id,
        challenge.DayIndex,
        challenge.StartsAt,
        challenge.EndsAt,
        challenge.ExerciseType,
        challenge.Title,
        challenge.Target,
        challenge.Unit,
        mine is null ? null : MySubmissionResponse.From(mine));
}
