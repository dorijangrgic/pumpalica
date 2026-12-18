using Pumpalica.Api.Application.Identity;
using System.Globalization;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace Pumpalica.Api.Http;

/// <summary>
/// Everything is stored and computed in UTC. On the way out, every timestamp is written in the caller's
/// time zone with its offset (e.g. "2026-12-18T00:00:00+01:00"), so the app can show it as is.
/// On the way in, every value is converted to UTC: one with an offset (or "Z") by that offset, one without
/// as a local time in the caller's time zone. So nothing below the API layer ever sees a non-UTC time,
/// and values read from the database (kind Unspecified) are treated as UTC.
/// </summary>
internal sealed class UserTimeZoneDateTimeConverter(ICurrentUser currentUser) : JsonConverter<DateTime>
{
    public override DateTime Read(ref Utf8JsonReader reader, Type typeToConvert, JsonSerializerOptions options)
    {
        var text = reader.GetString() ?? throw new JsonException("A date and time is required.");
        if (!DateTime.TryParse(text, CultureInfo.InvariantCulture, DateTimeStyles.RoundtripKind, out var value))
        {
            throw new JsonException($"\"{text}\" is not a valid date and time.");
        }

        try
        {
            return value.Kind switch
            {
                DateTimeKind.Utc => value,
                DateTimeKind.Local => value.ToUniversalTime(),
                _ => TimeZoneInfo.ConvertTimeToUtc(value, currentUser.TimeZone)
            };
        }
        catch (ArgumentException)
        {
            // A local time skipped by a daylight saving change, e.g. 02:30 on the spring-forward night.
            throw new JsonException($"\"{text}\" does not exist in your time zone.");
        }
    }

    public override void Write(Utf8JsonWriter writer, DateTime value, JsonSerializerOptions options)
    {
        var utc = value.Kind == DateTimeKind.Utc ? value : DateTime.SpecifyKind(value, DateTimeKind.Utc);
        writer.WriteStringValue(TimeZoneInfo.ConvertTime(new DateTimeOffset(utc), currentUser.TimeZone));
    }
}
