using Microsoft.EntityFrameworkCore;
using Pumpalica.Api.Domain.Entities;
using Pumpalica.Api.Domain.Enums;
using Pumpalica.Api.Infrastructure.Persistence;

namespace Pumpalica.Api.Features.Auth;

internal sealed class AuthRepository(PumpalicaDbContext db) : IAuthRepository
{
    public Task<bool> EmailExistsAsync(string email, CancellationToken cancellationToken = default) =>
        db.Set<User>().AnyAsync(u => u.Email == email, cancellationToken);

    public Task<bool> UsernameExistsAsync(string username, CancellationToken cancellationToken = default) =>
        db.Set<User>().AnyAsync(u => u.Username == username, cancellationToken);

    public Task<User?> GetUserByUsernameAsync(string username, CancellationToken cancellationToken = default) =>
        db.Set<User>().AsTracking().SingleOrDefaultAsync(u => u.Username == username, cancellationToken);

    public Task<User?> GetUserByEmailAsync(string email, CancellationToken cancellationToken = default) =>
        db.Set<User>().AsTracking().SingleOrDefaultAsync(u => u.Email == email, cancellationToken);

    public Task<User?> GetUserByIdAsync(int userId, CancellationToken cancellationToken = default) =>
        db.Set<User>().AsTracking().SingleOrDefaultAsync(u => u.Id == userId, cancellationToken);

    public void AddUser(User user) => db.Set<User>().Add(user);

    public Task<RefreshToken?> GetRefreshTokenAsync(string tokenHash, CancellationToken cancellationToken = default) =>
        db.Set<RefreshToken>().AsTracking().Include(t => t.User).SingleOrDefaultAsync(t => t.TokenHash == tokenHash, cancellationToken);

    public void AddRefreshToken(RefreshToken refreshToken) => db.Set<RefreshToken>().Add(refreshToken);

    public Task RevokeAllRefreshTokensAsync(int userId, DateTime revokedAt, CancellationToken cancellationToken = default) =>
        db.Set<RefreshToken>()
            .Where(t => t.UserId == userId && t.RevokedAt == null)
            .ExecuteUpdateAsync(s => s.SetProperty(t => t.RevokedAt, revokedAt), cancellationToken);

    public Task<UserToken?> GetUserTokenAsync(string tokenHash, UserTokenPurpose purpose, CancellationToken cancellationToken = default) =>
        db.Set<UserToken>().AsTracking().Include(t => t.User)
            .SingleOrDefaultAsync(t => t.TokenHash == tokenHash && t.Purpose == purpose, cancellationToken);

    public void AddUserToken(UserToken userToken) => db.Set<UserToken>().Add(userToken);
}
