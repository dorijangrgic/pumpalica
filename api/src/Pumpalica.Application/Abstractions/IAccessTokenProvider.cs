using Pumpalica.Domain.Entities;

namespace Pumpalica.Application.Abstractions;

public interface IAccessTokenProvider
{
    AccessToken Create(User user);
}

public sealed record AccessToken(string Token, DateTime ExpiresAt);
