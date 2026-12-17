namespace Pumpalica.Api.Common.Abstractions;

public sealed record AccessToken(string Token, DateTime ExpiresAt);
