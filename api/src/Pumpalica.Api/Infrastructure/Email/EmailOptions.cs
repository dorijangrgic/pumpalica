namespace Pumpalica.Api.Infrastructure.Email;

public sealed class EmailOptions
{
    public const string SectionName = "Email";

    /// <summary>Azure Communication Services connection string. Empty means e-mails are only logged.</summary>
    public string ConnectionString { get; set; } = string.Empty;

    /// <summary>Verified sender, e.g. DoNotReply@mail.example.com.</summary>
    public string SenderAddress { get; set; } = string.Empty;

    public bool IsConfigured => !string.IsNullOrWhiteSpace(ConnectionString);
}
