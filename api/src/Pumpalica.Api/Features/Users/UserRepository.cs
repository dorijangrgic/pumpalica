using Microsoft.EntityFrameworkCore;
using Pumpalica.Api.Domain.Entities;
using Pumpalica.Api.Infrastructure.Persistence;

namespace Pumpalica.Api.Features.Users;

internal sealed class UserRepository(PumpalicaDbContext db) : IUserRepository
{
    public Task<User?> GetByIdAsync(int userId, CancellationToken cancellationToken = default) =>
        db.Set<User>().AsTracking().SingleOrDefaultAsync(u => u.Id == userId, cancellationToken);

    public Task<User?> GetByIdReadOnlyAsync(int userId, CancellationToken cancellationToken = default) =>
        db.Set<User>().SingleOrDefaultAsync(u => u.Id == userId, cancellationToken);

    public Task<User?> GetByUsernameReadOnlyAsync(string username, CancellationToken cancellationToken = default) =>
        db.Set<User>().SingleOrDefaultAsync(u => u.Username == username, cancellationToken);

    public Task<bool> UsernameTakenAsync(string username, int exceptUserId, CancellationToken cancellationToken = default) =>
        db.Set<User>().AnyAsync(u => u.Username == username && u.Id != exceptUserId, cancellationToken);
}
