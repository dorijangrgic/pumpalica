namespace Pumpalica.Api.Features.Groups.Shared;

public static class GroupLimits
{
    public const int NameMaxLength = 60;

    /// <summary>Most usernames or e-mails one request may add or invite.</summary>
    public const int MaxPerRequest = 20;
}
