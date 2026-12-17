using Pumpalica.Api.Common.Abstractions;
using Pumpalica.Api.Domain.Common;

namespace Pumpalica.Api.Common;

/// <summary>The time zone of the user making the current request, taken from the access token.</summary>
public interface IUserTimeZone
{
    TimeZoneInfo Current { get; }
}

internal sealed class HttpUserTimeZone(IHttpContextAccessor httpContextAccessor) : IUserTimeZone
{
    public TimeZoneInfo Current
    {
        get
        {
            var timeZoneId = httpContextAccessor.HttpContext?.User.FindFirst(PumpalicaClaims.TimeZone)?.Value;
            return TimeZones.IsValid(timeZoneId)
                ? TimeZoneInfo.FindSystemTimeZoneById(timeZoneId!)
                : TimeZoneInfo.Utc;
        }
    }
}
