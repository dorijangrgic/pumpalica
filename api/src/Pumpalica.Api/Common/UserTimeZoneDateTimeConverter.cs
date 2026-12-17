using System.Text.Json.Serialization;
using System.Text.Json;

namespace Pumpalica.Api.Common;

/// <summary>
/// Everything is stored and computed in UTC. On the way out, every timestamp is written in the caller's
/// time zone with its offset (e.g. "2026-12-18T00:00:00+01:00"), so the app can show it as is.
/// On the way in, a value with an offset is converted to UTC; a value without one is taken as UTC.
/// </summary>
internal sealed class UserTimeZoneDateTimeConverter(IUserTimeZone userTimeZone) : JsonConverter<DateTime>
{
    public override DateTime Read(ref Utf8JsonReader reader, Type typeToConvert, JsonSerializerOptions options)
    {
        var text = reader.GetString() ?? throw new JsonException("A date and time is required.");
        if (!DateTimeOffset.TryParse(text, System.Globalization.CultureInfo.InvariantCulture,
                System.Globalization.DateTimeStyles.AssumeUniversal, out var value))
        {
            throw new JsonException($"\"{text}\" is not a valid date and time.");
        }

        return value.UtcDateTime;
    }

    public override void Write(Utf8JsonWriter writer, DateTime value, JsonSerializerOptions options)
    {
        var utc = value.Kind == DateTimeKind.Utc ? value : DateTime.SpecifyKind(value, DateTimeKind.Utc);
        writer.WriteStringValue(TimeZoneInfo.ConvertTime(new DateTimeOffset(utc), userTimeZone.Current));
    }
}
