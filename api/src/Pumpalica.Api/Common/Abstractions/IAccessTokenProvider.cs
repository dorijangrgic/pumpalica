using Pumpalica.Api.Domain.Entities;

namespace Pumpalica.Api.Common.Abstractions;

public interface IAccessTokenProvider
{
    AccessToken Create(User user);
}

public sealed record AccessToken(string Token, DateTime ExpiresAt);
