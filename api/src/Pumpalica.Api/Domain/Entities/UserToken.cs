using Pumpalica.Api.Domain.Enums;

namespace Pumpalica.Api.Domain.Entities;

/// <summary>One-time token sent by e-mail (e-mail confirmation, password reset). Only its hash is stored.</summary>
public class UserToken
{
    private UserToken()
    {
    }

    public static UserToken Create(User user, UserTokenPurpose purpose, string tokenHash, DateTime createdAt, DateTime expiresAt) => new()
    {
        User = user,
        Purpose = purpose,
        TokenHash = tokenHash,
        CreatedAt = createdAt,
        ExpiresAt = expiresAt
    };

    public int Id { get; set; }
    public int UserId { get; set; }
    public User User { get; set; } = null!;
    public UserTokenPurpose Purpose { get; set; }
    public string TokenHash { get; set; } = string.Empty;
    public DateTime CreatedAt { get; set; }
    public DateTime ExpiresAt { get; set; }
    public DateTime? UsedAt { get; set; }

    public bool IsUsable(DateTime utcNow) => UsedAt is null && ExpiresAt > utcNow;
}
