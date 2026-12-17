namespace Pumpalica.Application.Abstractions;

public static class PumpalicaClaims
{
    /// <summary>The user's IANA time zone, e.g. "Europe/Zagreb". Refreshed with every new access token.</summary>
    public const string TimeZone = "tz";
}
