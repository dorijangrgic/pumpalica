using Pumpalica.Api.Domain.Entities;

namespace Pumpalica.Api.Features.Users;

public interface IUserRepository
{
    Task<User?> GetByIdAsync(int userId, CancellationToken cancellationToken = default);

    Task<User?> GetByIdReadOnlyAsync(int userId, CancellationToken cancellationToken = default);

    Task<User?> GetByUsernameReadOnlyAsync(string username, CancellationToken cancellationToken = default);

    Task<bool> UsernameTakenAsync(string username, int exceptUserId, CancellationToken cancellationToken = default);
}
