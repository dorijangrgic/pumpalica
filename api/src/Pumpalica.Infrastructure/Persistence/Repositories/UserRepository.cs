using Pumpalica.Application.Common;
using Pumpalica.Application.Features.Users;
using Pumpalica.Domain.Common;
using Pumpalica.Domain.Entities;

namespace Pumpalica.Infrastructure.Persistence.Repositories;

internal sealed class UserRepository(PumpalicaDbContext db) : IUserRepository
{
    public async Task<Result<User>> GetByIdAsync(int userId, CancellationToken cancellationToken = default) =>
        await db.Users.FindAsync([userId], cancellationToken) is { } user
            ? user
            : CommonErrors.UserNotFound;
}
