using FluentValidation;
using Pumpalica.Api.Domain.Common;

namespace Pumpalica.Api.Application.Validation;

public static class TimeZoneRules
{
    /// <summary>An optional IANA time zone: null means "keep / use the default".</summary>
    public static IRuleBuilderOptions<T, string?> ValidOptionalTimeZone<T>(this IRuleBuilder<T, string?> rule) =>
        rule.Must(tz => tz is null || TimeZones.IsValid(tz)).WithMessage("Nepoznata vremenska zona.");
}
