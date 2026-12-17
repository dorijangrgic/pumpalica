using Pumpalica.Api.Domain.Entities;
using Pumpalica.Api.Domain.Enums;

namespace Pumpalica.Api.Features.Auth;

public interface IAuthRepository
{
    Task<bool> EmailExistsAsync(string email, CancellationToken cancellationToken = default);

    Task<bool> UsernameExistsAsync(string username, CancellationToken cancellationToken = default);

    Task<User?> GetUserByEmailAsync(string email, CancellationToken cancellationToken = default);

    Task<User?> GetUserByUsernameAsync(string username, CancellationToken cancellationToken = default);

    Task<User?> GetUserByIdAsync(int userId, CancellationToken cancellationToken = default);

    void AddUser(User user);

    /// <summary>Refresh token with its user.</summary>
    Task<RefreshToken?> GetRefreshTokenAsync(string tokenHash, CancellationToken cancellationToken = default);

    void AddRefreshToken(RefreshToken refreshToken);

    Task RevokeAllRefreshTokensAsync(int userId, DateTime revokedAt, CancellationToken cancellationToken = default);

    /// <summary>E-mail link token with its user.</summary>
    Task<UserToken?> GetUserTokenAsync(string tokenHash, UserTokenPurpose purpose, CancellationToken cancellationToken = default);

    void AddUserToken(UserToken userToken);
}
