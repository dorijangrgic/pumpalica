namespace Pumpalica.Api.Application.Security;

public sealed record AccessToken(string Token, DateTime ExpiresAt);
