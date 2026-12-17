using Microsoft.Extensions.Options;
using Pumpalica.Api.Common.Abstractions;
using Pumpalica.Api.Common;
using Pumpalica.Api.Domain.Common;
using Pumpalica.Api.Domain.Entities;
using Pumpalica.Api.Domain.Enums;
using Pumpalica.Api.Domain.Rules;

namespace Pumpalica.Api.Features.Submissions;

public interface ISubmissionService
{
    Task<Result<UploadTicketResponse>> CreateUploadAsync(int userId, int challengeId, CancellationToken cancellationToken);
    Task<Result<SubmissionResponse>> ConfirmAsync(int userId, int submissionId, ConfirmSubmissionRequest request, CancellationToken cancellationToken);
    Task<Result<SubmissionResponse>> GetAsync(int userId, int submissionId, CancellationToken cancellationToken);
    Task<Result<VideoUrlResponse>> GetVideoUrlAsync(int userId, int submissionId, CancellationToken cancellationToken);
    Task<Result<IReadOnlyList<SubmissionResponse>>> GetToReviewAsync(int userId, int groupId, CancellationToken cancellationToken);
    Task<Result<SubmissionResponse>> VoteAsync(int userId, int submissionId, VoteRequest request, CancellationToken cancellationToken);
}

internal sealed class SubmissionService(
    ISubmissionRepository repository,
    IMembershipRepository memberships,
    IUnitOfWork unitOfWork,
    IVideoStorage videoStorage,
    INotificationPublisher notifications,
    IOptions<GameRules> gameRules,
    TimeProvider timeProvider,
    ILogger<SubmissionService> logger) : ISubmissionService
{
    private readonly GameRules _rules = gameRules.Value;

    private DateTime UtcNow => timeProvider.GetUtcNow().UtcDateTime;

    public async Task<Result<UploadTicketResponse>> CreateUploadAsync(int userId, int challengeId, CancellationToken cancellationToken)
    {
        var challengeResult = await repository.GetChallengeAsync(challengeId, cancellationToken);
        if (challengeResult.IsFailure)
        {
            return challengeResult.Error;
        }

        var challenge = challengeResult.Value;
        var canSubmit = await CheckCanSubmitAsync(userId, challenge, cancellationToken);
        if (canSubmit.IsFailure)
        {
            return canSubmit.Error;
        }

        var submission = await repository.GetForUserAsync(challengeId, userId, cancellationToken);
        if (submission is null)
        {
            submission = new Submission
            {
                ChallengeId = challengeId,
                UserId = userId,
                Status = SubmissionStatus.AwaitingUpload,
                CreatedAt = UtcNow
            };
            repository.Add(submission);
        }

        // A started but never confirmed re-upload may have left a blob behind; it is replaced by the new one.
        var abandonedVideoId = submission.PendingVideoId;
        submission.PendingVideoId = Guid.NewGuid();
        await unitOfWork.SaveChangesAsync(cancellationToken);
        await DeleteVideoAsync(abandonedVideoId);

        var uploadUrl = videoStorage.CreateUploadUrl(submission.PendingVideoId.Value);
        return new UploadTicketResponse(submission.Id, submission.PendingVideoId.Value, uploadUrl.Url, uploadUrl.ExpiresAt);
    }

    public async Task<Result<SubmissionResponse>> ConfirmAsync(int userId, int submissionId, ConfirmSubmissionRequest request, CancellationToken cancellationToken)
    {
        var submissionResult = await repository.GetAsync(submissionId, cancellationToken);
        if (submissionResult.IsFailure || submissionResult.Value.UserId != userId)
        {
            return SubmissionErrors.NotFound;
        }

        var submission = submissionResult.Value;
        var canSubmit = await CheckCanSubmitAsync(userId, submission.Challenge, cancellationToken);
        if (canSubmit.IsFailure)
        {
            return canSubmit.Error;
        }

        if (submission.PendingVideoId != request.VideoId)
        {
            return SubmissionErrors.UnknownUpload;
        }

        if (!await videoStorage.ExistsAsync(request.VideoId, cancellationToken))
        {
            return SubmissionErrors.VideoMissing;
        }

        var previousVideoId = submission.VideoId;
        var isFirstSubmission = submission.Status == SubmissionStatus.AwaitingUpload;

        submission.VideoId = request.VideoId;
        submission.PendingVideoId = null;
        submission.Status = SubmissionStatus.Submitted;
        submission.SubmittedAt = UtcNow;
        submission.AiResult = request.AiResult;
        submission.AiDetails = request.AiDetails;
        submission.AiVerdict = SubmissionRules.AiVerdict(submission.Challenge, request.AiResult);

        // Votes were cast on the old video, so a new recording starts the vote again.
        repository.RemoveVotes(submission.Votes);
        submission.Votes.Clear();
        await unitOfWork.SaveChangesAsync(cancellationToken);

        // The old recording is no longer shown to anyone, so it goes from storage too.
        await DeleteVideoAsync(previousVideoId);

        if (isFirstSubmission)
        {
            await NotifySubmittedAsync(submission, cancellationToken);
        }

        return ToResponse(submission, userId);
    }

    public async Task<Result<SubmissionResponse>> GetAsync(int userId, int submissionId, CancellationToken cancellationToken)
    {
        var submissionResult = await GetVisibleSubmissionAsync(userId, submissionId, cancellationToken);
        return submissionResult.IsSuccess ? ToResponse(submissionResult.Value, userId) : submissionResult.Error;
    }

    public async Task<Result<VideoUrlResponse>> GetVideoUrlAsync(int userId, int submissionId, CancellationToken cancellationToken)
    {
        var submissionResult = await GetVisibleSubmissionAsync(userId, submissionId, cancellationToken);
        if (submissionResult.IsFailure)
        {
            return submissionResult.Error;
        }

        if (submissionResult.Value.VideoId is not { } videoId)
        {
            return SubmissionErrors.NoVideo;
        }

        var readUrl = videoStorage.CreateReadUrl(videoId);
        return new VideoUrlResponse(readUrl.Url, readUrl.ExpiresAt);
    }

    public async Task<Result<IReadOnlyList<SubmissionResponse>>> GetToReviewAsync(int userId, int groupId, CancellationToken cancellationToken)
    {
        if (await memberships.GetActiveAsync(groupId, userId, cancellationToken) is null)
        {
            return CommonErrors.NotGroupMember;
        }

        var submissions = await repository.GetToReviewAsync(groupId, userId, cancellationToken);
        IReadOnlyList<SubmissionResponse> response = submissions
            .Where(s => UtcNow < VotingClosesAt(s))
            .OrderBy(s => s.SubmittedAt)
            .Select(s => ToResponse(s, userId))
            .ToList();
        return Result.Success(response);
    }

    public async Task<Result<SubmissionResponse>> VoteAsync(int userId, int submissionId, VoteRequest request, CancellationToken cancellationToken)
    {
        var submissionResult = await GetVisibleSubmissionAsync(userId, submissionId, cancellationToken);
        if (submissionResult.IsFailure)
        {
            return submissionResult.Error;
        }

        var submission = submissionResult.Value;
        if (submission.UserId == userId)
        {
            return SubmissionErrors.CannotVoteOwn;
        }

        if (submission.Status != SubmissionStatus.Submitted || UtcNow >= VotingClosesAt(submission))
        {
            return SubmissionErrors.VotingClosed;
        }

        var vote = submission.Votes.SingleOrDefault(v => v.VoterId == userId);
        if (vote is null)
        {
            vote = new Vote { SubmissionId = submission.Id, VoterId = userId, CreatedAt = UtcNow };
            submission.Votes.Add(vote);
        }

        vote.IsPass = request.IsPass;
        vote.UpdatedAt = UtcNow;
        await unitOfWork.SaveChangesAsync(cancellationToken);

        return ToResponse(submission, userId);
    }

    private async Task<Result> CheckCanSubmitAsync(int userId, Challenge challenge, CancellationToken cancellationToken)
    {
        var week = challenge.Week;
        if (await memberships.GetActiveAsync(week.GroupId, userId, cancellationToken) is null)
        {
            return CommonErrors.NotGroupMember;
        }

        if (!await repository.IsEmailConfirmedAsync(userId, cancellationToken))
        {
            return SubmissionErrors.EmailNotConfirmed;
        }

        if (week.Status != WeekStatus.Active)
        {
            return SubmissionErrors.WeekNotActive;
        }

        return challenge.Contains(UtcNow) ? Result.Success() : SubmissionErrors.NotToday;
    }

    private async Task<Result<Submission>> GetVisibleSubmissionAsync(int userId, int submissionId, CancellationToken cancellationToken)
    {
        var submissionResult = await repository.GetAsync(submissionId, cancellationToken);
        if (submissionResult.IsFailure)
        {
            return submissionResult.Error;
        }

        var submission = submissionResult.Value;
        if (submission.Status == SubmissionStatus.AwaitingUpload && submission.UserId != userId)
        {
            return SubmissionErrors.NotFound;
        }

        return await memberships.GetActiveAsync(submission.Challenge.Week.GroupId, userId, cancellationToken) is null
            ? CommonErrors.NotGroupMember
            : submission;
    }

    private async Task NotifySubmittedAsync(Submission submission, CancellationToken cancellationToken)
    {
        var challenge = submission.Challenge;
        var groupId = challenge.Week.GroupId;
        var recipients = (await memberships.GetActiveMemberIdsAsync(groupId, cancellationToken))
            .Where(id => id != submission.UserId)
            .ToList();
        var message = Notifications.Submitted(groupId, submission.User.Username, challenge.Title, challenge.Target, Notifications.UnitLabel(challenge.Unit));
        await notifications.PublishAsync(recipients, message, cancellationToken);
    }

    /// <summary>Storage clean-up after the database is saved: a failure is logged, never shown to the user.</summary>
    private async Task DeleteVideoAsync(Guid? videoId)
    {
        if (videoId is not { } id)
        {
            return;
        }

        try
        {
            await videoStorage.DeleteAsync(id, CancellationToken.None);
        }
        catch (Exception ex)
        {
            logger.LogWarning(ex, "Video {VideoId} was not removed from storage", id);
        }
    }

    private DateTime VotingClosesAt(Submission submission) =>
        SubmissionRules.VotingClosesAt(submission.Challenge, _rules);

    private SubmissionResponse ToResponse(Submission submission, int userId)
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
            submission.Votes.SingleOrDefault(v => v.VoterId == userId)?.IsPass,
            VotingClosesAt(submission));
    }
}
