using FluentValidation;
using Pumpalica.Domain.Enums;

namespace Pumpalica.Application.Features.Submissions;

public sealed record UploadTicketResponse(int SubmissionId, Guid VideoId, Uri UploadUrl, DateTime UploadUrlExpiresAt);

/// <param name="AiResult">Reps or seconds counted on the device by MediaPipe.</param>
/// <param name="AiDetails">Optional raw analysis as JSON, kept for later checks.</param>
public sealed record ConfirmSubmissionRequest(Guid VideoId, int? AiResult, string? AiDetails);

public sealed record VoteRequest(bool IsPass);

public sealed record VideoUrlResponse(Uri Url, DateTime ExpiresAt);

public sealed record SubmissionResponse(
    int Id,
    int ChallengeId,
    int UserId,
    string Nickname,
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
    DateTime VotingClosesAt);

public sealed class ConfirmSubmissionRequestValidator : AbstractValidator<ConfirmSubmissionRequest>
{
    public ConfirmSubmissionRequestValidator()
    {
        RuleFor(x => x.VideoId).NotEmpty();
        RuleFor(x => x.AiResult).InclusiveBetween(0, 100_000).When(x => x.AiResult is not null);
        RuleFor(x => x.AiDetails).MaximumLength(20_000);
    }
}
