using Microsoft.EntityFrameworkCore.Storage.ValueConversion;

namespace Pumpalica.Api.Infrastructure.Persistence;

/// <summary>Refuses non-UTC values on write and marks values read from the database as UTC.</summary>
internal sealed class UtcDateTimeConverter() : ValueConverter<DateTime, DateTime>(
    value => ToUtc(value),
    value => DateTime.SpecifyKind(value, DateTimeKind.Utc))
{
    private static DateTime ToUtc(DateTime value) => value.Kind switch
    {
        DateTimeKind.Utc => value,
        DateTimeKind.Local => value.ToUniversalTime(),
        _ => throw new InvalidOperationException("Only UTC timestamps can be stored.")
    };
}
