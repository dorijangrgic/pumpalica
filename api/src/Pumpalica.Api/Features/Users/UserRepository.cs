using Microsoft.EntityFrameworkCore;
using Pumpalica.Api.Common;
using Pumpalica.Api.Domain.Common;
using Pumpalica.Api.Domain.Entities;
using Pumpalica.Api.Infrastructure.Persistence;

namespace Pumpalica.Api.Features.Users;

internal sealed class UserRepository(PumpalicaDbContext db) : IUserRepository
{
    public async Task<Result<User>> GetByIdAsync(int userId, CancellationToken cancellationToken = default) =>
        await db.Set<User>().AsTracking().SingleOrDefaultAsync(u => u.Id == userId, cancellationToken) is { } user
            ? user
            : CommonErrors.UserNotFound;
}
