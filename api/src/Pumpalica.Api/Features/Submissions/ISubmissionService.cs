using Pumpalica.Api.Domain.Common;
using Pumpalica.Api.Features.Submissions.Confirm;
using Pumpalica.Api.Features.Submissions.CreateUpload;
using Pumpalica.Api.Features.Submissions.Shared;
using Pumpalica.Api.Features.Submissions.GetVideoUrl;
using Pumpalica.Api.Features.Submissions.CastVote;

namespace Pumpalica.Api.Features.Submissions;

public interface ISubmissionService
{
    Task<Result<UploadTicketResponse>> CreateUploadAsync(int challengeId, CancellationToken cancellationToken);
    Task<Result<SubmissionResponse>> ConfirmAsync(int submissionId, ConfirmSubmissionRequest request, CancellationToken cancellationToken);
    Task<Result<SubmissionResponse>> GetAsync(int submissionId, CancellationToken cancellationToken);
    Task<Result<VideoUrlResponse>> GetVideoUrlAsync(int submissionId, CancellationToken cancellationToken);
    Task<Result<IReadOnlyList<SubmissionResponse>>> GetToReviewAsync(int groupId, CancellationToken cancellationToken);
    Task<Result<SubmissionResponse>> VoteAsync(int submissionId, VoteRequest request, CancellationToken cancellationToken);
}
