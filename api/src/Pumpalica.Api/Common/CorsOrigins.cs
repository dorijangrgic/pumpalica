namespace Pumpalica.Api.Common;

public static class CorsOrigins
{
    /// <summary>
    /// PWA origins from Cors:AllowedOrigins. They must match the browser's Origin header exactly,
    /// so a trailing slash or stray space is removed.
    /// </summary>
    public static string[] From(IConfiguration configuration) =>
        (configuration.GetSection("Cors:AllowedOrigins").Get<string[]>() ?? [])
            .Select(origin => origin.Trim().TrimEnd('/'))
            .Where(origin => origin.Length > 0)
            .Distinct()
            .ToArray();
}
