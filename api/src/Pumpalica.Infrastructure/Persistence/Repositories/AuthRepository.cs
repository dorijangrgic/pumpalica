using Pumpalica.Application.Common;
using Pumpalica.Application.Features.Auth;
using Pumpalica.Domain.Common;
using Pumpalica.Domain.Entities;
using Pumpalica.Domain.Enums;
using Microsoft.EntityFrameworkCore;

namespace Pumpalica.Infrastructure.Persistence.Repositories;

internal sealed class AuthRepository(PumpalicaDbContext db) : IAuthRepository
{
    private static readonly Error TokenNotFound = Error.NotFound("token.not_found", "Token ne postoji.");

    public Task<bool> EmailExistsAsync(string email, CancellationToken cancellationToken = default) =>
        db.Users.AnyAsync(u => u.Email == email, cancellationToken);

    public async Task<Result<User>> GetUserByEmailAsync(string email, CancellationToken cancellationToken = default) =>
        await db.Users.SingleOrDefaultAsync(u => u.Email == email, cancellationToken) is { } user
            ? user
            : CommonErrors.UserNotFound;

    public async Task<Result<User>> GetUserByIdAsync(int userId, CancellationToken cancellationToken = default) =>
        await db.Users.FindAsync([userId], cancellationToken) is { } user
            ? user
            : CommonErrors.UserNotFound;

    public void AddUser(User user) => db.Users.Add(user);

    public async Task<Result<RefreshToken>> GetRefreshTokenAsync(string tokenHash, CancellationToken cancellationToken = default) =>
        await db.RefreshTokens.Include(t => t.User).SingleOrDefaultAsync(t => t.TokenHash == tokenHash, cancellationToken) is { } token
            ? token
            : TokenNotFound;

    public void AddRefreshToken(RefreshToken refreshToken) => db.RefreshTokens.Add(refreshToken);

    public Task RevokeAllRefreshTokensAsync(int userId, DateTime revokedAt, CancellationToken cancellationToken = default) =>
        db.RefreshTokens
            .Where(t => t.UserId == userId && t.RevokedAt == null)
            .ExecuteUpdateAsync(s => s.SetProperty(t => t.RevokedAt, revokedAt), cancellationToken);

    public async Task<Result<UserToken>> GetUserTokenAsync(string tokenHash, UserTokenPurpose purpose, CancellationToken cancellationToken = default) =>
        await db.UserTokens.Include(t => t.User)
            .SingleOrDefaultAsync(t => t.TokenHash == tokenHash && t.Purpose == purpose, cancellationToken) is { } token
            ? token
            : TokenNotFound;

    public void AddUserToken(UserToken userToken) => db.UserTokens.Add(userToken);
}
