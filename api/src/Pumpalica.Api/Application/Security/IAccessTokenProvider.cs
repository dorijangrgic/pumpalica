using Pumpalica.Api.Domain.Entities;

namespace Pumpalica.Api.Application.Security;

public interface IAccessTokenProvider
{
    AccessToken Create(User user);
}
