using Pumpalica.Api.Domain.Entities;

namespace Pumpalica.Api.Common.Abstractions;

public interface IAccessTokenProvider
{
    AccessToken Create(User user);
}
