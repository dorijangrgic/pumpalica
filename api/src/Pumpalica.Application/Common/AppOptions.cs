namespace Pumpalica.Application.Common;

public sealed class AppOptions
{
    public const string SectionName = "App";

    /// <summary>Base URL of the PWA, used for links in e-mails and notifications.</summary>
    public string FrontendBaseUrl { get; set; } = "http://localhost:5173";

    public int RefreshTokenLifetimeHours { get; set; } = 4;
    public int EmailConfirmationLifetimeHours { get; set; } = 48;
    public int PasswordResetLifetimeMinutes { get; set; } = 60;
}
