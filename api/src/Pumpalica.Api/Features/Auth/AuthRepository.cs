using Microsoft.EntityFrameworkCore;
using Pumpalica.Api.Common;
using Pumpalica.Api.Domain.Common;
using Pumpalica.Api.Domain.Entities;
using Pumpalica.Api.Domain.Enums;
using Pumpalica.Api.Infrastructure.Persistence;

namespace Pumpalica.Api.Features.Auth;

internal sealed class AuthRepository(PumpalicaDbContext db) : IAuthRepository
{
    private static readonly Error TokenNotFound = Error.NotFound("token.not_found", "Token ne postoji.");

    public Task<bool> EmailExistsAsync(string email, CancellationToken cancellationToken = default) =>
        db.Set<User>().AnyAsync(u => u.Email == email, cancellationToken);

    public Task<bool> UsernameExistsAsync(string username, CancellationToken cancellationToken = default) =>
        db.Set<User>().AnyAsync(u => u.Username == username, cancellationToken);

    public async Task<Result<User>> GetUserByUsernameAsync(string username, CancellationToken cancellationToken = default) =>
        await db.Set<User>().AsTracking().SingleOrDefaultAsync(u => u.Username == username, cancellationToken) is { } user
            ? user
            : CommonErrors.UserNotFound;

    public async Task<Result<User>> GetUserByEmailAsync(string email, CancellationToken cancellationToken = default) =>
        await db.Set<User>().AsTracking().SingleOrDefaultAsync(u => u.Email == email, cancellationToken) is { } user
            ? user
            : CommonErrors.UserNotFound;

    public async Task<Result<User>> GetUserByIdAsync(int userId, CancellationToken cancellationToken = default) =>
        await db.Set<User>().AsTracking().SingleOrDefaultAsync(u => u.Id == userId, cancellationToken) is { } user
            ? user
            : CommonErrors.UserNotFound;

    public void AddUser(User user) => db.Set<User>().Add(user);

    public async Task<Result<RefreshToken>> GetRefreshTokenAsync(string tokenHash, CancellationToken cancellationToken = default) =>
        await db.Set<RefreshToken>().AsTracking().Include(t => t.User).SingleOrDefaultAsync(t => t.TokenHash == tokenHash, cancellationToken) is { } token
            ? token
            : TokenNotFound;

    public void AddRefreshToken(RefreshToken refreshToken) => db.Set<RefreshToken>().Add(refreshToken);

    public Task RevokeAllRefreshTokensAsync(int userId, DateTime revokedAt, CancellationToken cancellationToken = default) =>
        db.Set<RefreshToken>()
            .Where(t => t.UserId == userId && t.RevokedAt == null)
            .ExecuteUpdateAsync(s => s.SetProperty(t => t.RevokedAt, revokedAt), cancellationToken);

    public async Task<Result<UserToken>> GetUserTokenAsync(string tokenHash, UserTokenPurpose purpose, CancellationToken cancellationToken = default) =>
        await db.Set<UserToken>().AsTracking().Include(t => t.User)
            .SingleOrDefaultAsync(t => t.TokenHash == tokenHash && t.Purpose == purpose, cancellationToken) is { } token
            ? token
            : TokenNotFound;

    public void AddUserToken(UserToken userToken) => db.Set<UserToken>().Add(userToken);
}
