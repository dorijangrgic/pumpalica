namespace Pumpalica.Api.Domain.Entities;

public class PushSubscription
{
    private PushSubscription()
    {
    }

    /// <summary>A browser's subscription; its owner and keys are set by <see cref="AssignTo"/>.</summary>
    public static PushSubscription Create(string endpoint, DateTime createdAt) => new()
    {
        Endpoint = endpoint,
        CreatedAt = createdAt
    };

    public void AssignTo(int userId, string p256dh, string auth)
    {
        UserId = userId;
        P256dh = p256dh;
        Auth = auth;
    }

    public int Id { get; set; }
    public int UserId { get; set; }
    public User User { get; set; } = null!;
    public string Endpoint { get; set; } = string.Empty;
    public string P256dh { get; set; } = string.Empty;
    public string Auth { get; set; } = string.Empty;
    public DateTime CreatedAt { get; set; }
}
