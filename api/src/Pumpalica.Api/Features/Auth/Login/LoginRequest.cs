namespace Pumpalica.Api.Features.Auth.Login;

/// <summary>Login is either the e-mail or the username.</summary>
public sealed record LoginRequest(string Login, string Password);
