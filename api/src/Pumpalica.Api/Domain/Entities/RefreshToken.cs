namespace Pumpalica.Api.Domain.Entities;

public class RefreshToken
{
    private RefreshToken()
    {
    }

    public static RefreshToken Create(User user, string tokenHash, DateTime createdAt, DateTime expiresAt) => new()
    {
        User = user,
        TokenHash = tokenHash,
        CreatedAt = createdAt,
        ExpiresAt = expiresAt
    };

    public int Id { get; set; }
    public int UserId { get; set; }
    public User User { get; set; } = null!;
    public string TokenHash { get; set; } = string.Empty;
    public DateTime CreatedAt { get; set; }
    public DateTime ExpiresAt { get; set; }
    public DateTime? RevokedAt { get; set; }

    public bool IsRevoked => RevokedAt is not null;

    public bool IsActive(DateTime utcNow) => !IsRevoked && ExpiresAt > utcNow;
}
