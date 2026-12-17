namespace Pumpalica.Api.Infrastructure.Storage;

public sealed class StorageOptions
{
    public const string SectionName = "Storage";

    /// <summary>Storage account connection string with the account key (needed to sign SAS links). Empty means the fake stub.</summary>
    public string ConnectionString { get; set; } = string.Empty;

    /// <summary>Blob container that holds the videos; created on start if missing.</summary>
    public string VideoContainer { get; set; } = "videos";

    public int UploadUrlLifetimeMinutes { get; set; } = 30;
    public int ReadUrlLifetimeMinutes { get; set; } = 60;

    public bool IsConfigured => !string.IsNullOrWhiteSpace(ConnectionString);
}
