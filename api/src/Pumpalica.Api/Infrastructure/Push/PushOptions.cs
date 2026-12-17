namespace Pumpalica.Api.Infrastructure.Push;

/// <summary>VAPID keys for Web Push. Empty keys mean push messages are only logged.</summary>
public sealed class PushOptions
{
    public const string SectionName = "Push";

    /// <summary>Public key (base64url, uncompressed P-256 point); the web app subscribes with the same value.</summary>
    public string PublicKey { get; set; } = string.Empty;

    /// <summary>Private key (base64url). Secret.</summary>
    public string PrivateKey { get; set; } = string.Empty;

    /// <summary>Contact for push services: mailto: address or https URL.</summary>
    public string Subject { get; set; } = string.Empty;

    /// <summary>Icon shown with every notification, relative to the web app.</summary>
    public string Icon { get; set; } = "/icons/icon-192x192.png";

    public bool IsConfigured => !string.IsNullOrWhiteSpace(PublicKey) && !string.IsNullOrWhiteSpace(PrivateKey);
}
