using Pumpalica.Application.Abstractions;
using Pumpalica.Domain.Entities;
using Microsoft.EntityFrameworkCore;

namespace Pumpalica.Infrastructure.Persistence;

public sealed class PumpalicaDbContext(DbContextOptions<PumpalicaDbContext> options) : DbContext(options), IUnitOfWork
{
    public DbSet<User> Users => Set<User>();
    public DbSet<RefreshToken> RefreshTokens => Set<RefreshToken>();
    public DbSet<UserToken> UserTokens => Set<UserToken>();
    public DbSet<Group> Groups => Set<Group>();
    public DbSet<GroupMember> GroupMembers => Set<GroupMember>();
    public DbSet<Invitation> Invitations => Set<Invitation>();
    public DbSet<Week> Weeks => Set<Week>();
    public DbSet<Challenge> Challenges => Set<Challenge>();
    public DbSet<Submission> Submissions => Set<Submission>();
    public DbSet<Vote> Votes => Set<Vote>();
    public DbSet<Point> Points => Set<Point>();
    public DbSet<PushSubscription> PushSubscriptions => Set<PushSubscription>();

    async Task IUnitOfWork.SaveChangesAsync(CancellationToken cancellationToken) =>
        await base.SaveChangesAsync(cancellationToken);

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.ApplyConfigurationsFromAssembly(typeof(PumpalicaDbContext).Assembly);
        modelBuilder.ApplySnakeCaseNames();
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
