using Pumpalica.Api.Application.Storage;


namespace Pumpalica.Api.Features.Submissions.CreateUpload;

public sealed record UploadTicketResponse(int SubmissionId, Guid VideoId, Uri UploadUrl, DateTime UploadUrlExpiresAt)
{
    public static UploadTicketResponse Create(int submissionId, Guid videoId, SignedUrl uploadUrl) =>
        new(submissionId, videoId, uploadUrl.Url, uploadUrl.ExpiresAt);
}
