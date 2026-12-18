namespace Pumpalica.Api.Application.Security;

public sealed record SecureToken(string Value, string Hash);
