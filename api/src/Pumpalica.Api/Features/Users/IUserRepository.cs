using Pumpalica.Api.Domain.Common;
using Pumpalica.Api.Domain.Entities;

namespace Pumpalica.Api.Features.Users;

public interface IUserRepository
{
    Task<Result<User>> GetByIdAsync(int userId, CancellationToken cancellationToken = default);

    Task<Result<User>> GetByUsernameAsync(string username, CancellationToken cancellationToken = default);

    Task<bool> UsernameTakenAsync(string username, int exceptUserId, CancellationToken cancellationToken = default);
}
