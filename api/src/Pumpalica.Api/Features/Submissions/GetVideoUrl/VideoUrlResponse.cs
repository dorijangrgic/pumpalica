using Pumpalica.Api.Application.Storage;


namespace Pumpalica.Api.Features.Submissions.GetVideoUrl;

public sealed record VideoUrlResponse(Uri Url, DateTime ExpiresAt)
{
    public static VideoUrlResponse From(SignedUrl readUrl) => new(readUrl.Url, readUrl.ExpiresAt);
}
