using Microsoft.EntityFrameworkCore;
using Pumpalica.Api.Common.Abstractions;
using Pumpalica.Api.Domain.Entities;

namespace Pumpalica.Api.Infrastructure.Persistence;

/// <summary>
/// No DbSet properties on purpose: without them EF names each table after its entity class (singular),
/// and UseSnakeCaseNamingConvention turns tables, columns, keys and indexes into snake_case.
/// Repositories use Set&lt;T&gt;().
/// </summary>
public sealed class PumpalicaDbContext(DbContextOptions<PumpalicaDbContext> options) : DbContext(options), IUnitOfWork
{
    async Task IUnitOfWork.SaveChangesAsync(CancellationToken cancellationToken) =>
        await base.SaveChangesAsync(cancellationToken);

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.ApplyConfigurationsFromAssembly(typeof(PumpalicaDbContext).Assembly);
    }

    protected override void ConfigureConventions(ModelConfigurationBuilder configurationBuilder)
    {
        // Enums are stored as readable text, e.g. "Active" instead of 2.
        configurationBuilder.Properties<Enum>().HaveConversion<string>().HaveMaxLength(32);
        configurationBuilder.Properties<string>().HaveMaxLength(256);

        // Every timestamp is stored in UTC and read back as UTC, so the API always returns "...Z".
        configurationBuilder.Properties<DateTime>().HaveConversion<UtcDateTimeConverter>();
    }
}
