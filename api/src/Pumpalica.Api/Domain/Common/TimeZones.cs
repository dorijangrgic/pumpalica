namespace Pumpalica.Api.Domain.Common;

/// <summary>Converts between UTC and the local calendar of a user or group (IANA time zone ids).</summary>
public static class TimeZones
{
    public const string Default = "Europe/Zagreb";

    public static bool IsValid(string? timeZoneId) =>
        !string.IsNullOrWhiteSpace(timeZoneId) && TimeZoneInfo.TryFindSystemTimeZoneById(timeZoneId, out _);

    public static DateTime ToLocal(DateTime utc, string timeZoneId) =>
        TimeZoneInfo.ConvertTimeFromUtc(DateTime.SpecifyKind(utc, DateTimeKind.Utc), Find(timeZoneId));

    public static DateOnly LocalDate(DateTime utc, string timeZoneId) =>
        DateOnly.FromDateTime(ToLocal(utc, timeZoneId));

    public static DateTime StartOfDayUtc(DateOnly date, string timeZoneId)
    {
        var localMidnight = date.ToDateTime(TimeOnly.MinValue, DateTimeKind.Unspecified);
        return TimeZoneInfo.ConvertTimeToUtc(localMidnight, Find(timeZoneId));
    }

    private static TimeZoneInfo Find(string timeZoneId) => TimeZoneInfo.FindSystemTimeZoneById(timeZoneId);
}
