namespace Pumpalica.Api.Domain.Entities;

public class Invitation
{
    public int Id { get; set; }
    public int GroupId { get; set; }
    public Group Group { get; set; } = null!;
    public string Email { get; set; } = string.Empty;
    public string TokenHash { get; set; } = string.Empty;
    public int InvitedById { get; set; }
    public User InvitedBy { get; set; } = null!;
    public DateTime CreatedAt { get; set; }
    public DateTime ExpiresAt { get; set; }
    public DateTime? AcceptedAt { get; set; }
    public DateTime? RevokedAt { get; set; }

    public bool IsPending(DateTime utcNow) => AcceptedAt is null && RevokedAt is null && ExpiresAt > utcNow;
}
