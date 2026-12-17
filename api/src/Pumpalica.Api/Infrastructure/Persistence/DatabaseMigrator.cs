using Microsoft.EntityFrameworkCore;

namespace Pumpalica.Api.Infrastructure.Persistence;

public static class DatabaseMigrator
{
    /// <summary>
    /// Applies pending EF migrations when the API starts, in every environment, so a deploy needs no separate
    /// migration step. Migrations are idempotent: an up-to-date database is left as it is.
    /// </summary>
    public static async Task MigrateDatabaseAsync(this WebApplication app)
    {
        await using var scope = app.Services.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<PumpalicaDbContext>();
        var logger = scope.ServiceProvider.GetRequiredService<ILogger<PumpalicaDbContext>>();

        var pending = (await db.Database.GetPendingMigrationsAsync()).ToList();
        if (pending.Count == 0)
        {
            logger.LogInformation("Database is up to date.");
            return;
        }

        logger.LogInformation("Applying {Count} migration(s): {Migrations}", pending.Count, string.Join(", ", pending));
        await db.Database.MigrateAsync();
    }
}
