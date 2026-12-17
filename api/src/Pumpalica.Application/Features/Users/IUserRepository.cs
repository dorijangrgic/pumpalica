using Pumpalica.Domain.Common;
using Pumpalica.Domain.Entities;

namespace Pumpalica.Application.Features.Users;

public interface IUserRepository
{
    Task<Result<User>> GetByIdAsync(int userId, CancellationToken cancellationToken = default);
}
