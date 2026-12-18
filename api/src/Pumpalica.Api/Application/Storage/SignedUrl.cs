namespace Pumpalica.Api.Application.Storage;

public sealed record SignedUrl(Uri Url, DateTime ExpiresAt);
