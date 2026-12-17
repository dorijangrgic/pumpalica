namespace Pumpalica.Api.Common.Abstractions;

public sealed record SignedUrl(Uri Url, DateTime ExpiresAt);
