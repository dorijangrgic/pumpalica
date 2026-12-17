using Pumpalica.Api.Domain.Common;
using Pumpalica.Api.Domain.Entities;

namespace Pumpalica.Api.Features.Users;

public interface IUserRepository
{
    Task<Result<User>> GetByIdAsync(int userId, CancellationToken cancellationToken = default);
}
