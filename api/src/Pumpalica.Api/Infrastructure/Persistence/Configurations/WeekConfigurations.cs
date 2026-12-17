using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Microsoft.EntityFrameworkCore;
using Pumpalica.Api.Domain.Entities;

namespace Pumpalica.Api.Infrastructure.Persistence.Configurations;

internal sealed class WeekConfiguration : IEntityTypeConfiguration<Week>
{
    public void Configure(EntityTypeBuilder<Week> builder)
    {
        builder.HasIndex(w => new { w.GroupId, w.Status });
        builder.Ignore(w => w.IsEditable);
        builder.HasOne(w => w.Group).WithMany().HasForeignKey(w => w.GroupId).OnDelete(DeleteBehavior.Cascade);
        builder.HasOne(w => w.CreatedBy).WithMany().HasForeignKey(w => w.CreatedById).OnDelete(DeleteBehavior.Restrict);
    }
}

internal sealed class ChallengeConfiguration : IEntityTypeConfiguration<Challenge>
{
    public void Configure(EntityTypeBuilder<Challenge> builder)
    {
        builder.HasIndex(c => new { c.WeekId, c.DayIndex }).IsUnique();
        builder.Property(c => c.Title).HasMaxLength(80);
        builder.HasOne(c => c.Week).WithMany(w => w.Challenges).HasForeignKey(c => c.WeekId).OnDelete(DeleteBehavior.Cascade);
    }
}

internal sealed class SubmissionConfiguration : IEntityTypeConfiguration<Submission>
{
    public void Configure(EntityTypeBuilder<Submission> builder)
    {
        builder.HasIndex(s => new { s.ChallengeId, s.UserId }).IsUnique();
        builder.HasIndex(s => s.Status);
        builder.Property(s => s.AiDetails).HasColumnType("nvarchar(max)");
        builder.HasOne(s => s.Challenge).WithMany().HasForeignKey(s => s.ChallengeId).OnDelete(DeleteBehavior.Cascade);
        builder.HasOne(s => s.User).WithMany().HasForeignKey(s => s.UserId).OnDelete(DeleteBehavior.Restrict);
    }
}

internal sealed class VoteConfiguration : IEntityTypeConfiguration<Vote>
{
    public void Configure(EntityTypeBuilder<Vote> builder)
    {
        builder.HasKey(v => new { v.SubmissionId, v.VoterId });
        builder.HasOne(v => v.Submission).WithMany(s => s.Votes).HasForeignKey(v => v.SubmissionId).OnDelete(DeleteBehavior.Cascade);
        builder.HasOne(v => v.Voter).WithMany().HasForeignKey(v => v.VoterId).OnDelete(DeleteBehavior.Restrict);
    }
}

internal sealed class PointConfiguration : IEntityTypeConfiguration<Point>
{
    public void Configure(EntityTypeBuilder<Point> builder)
    {
        builder.HasIndex(p => new { p.GroupId, p.EarnedAt });
        builder.HasIndex(p => p.WeekId);
        builder.HasOne(p => p.User).WithMany().HasForeignKey(p => p.UserId).OnDelete(DeleteBehavior.Restrict);
        builder.HasOne<Group>().WithMany().HasForeignKey(p => p.GroupId).OnDelete(DeleteBehavior.Restrict);
        builder.HasOne<Week>().WithMany().HasForeignKey(p => p.WeekId).OnDelete(DeleteBehavior.Restrict);
        builder.HasOne<Submission>().WithMany().HasForeignKey(p => p.SubmissionId).OnDelete(DeleteBehavior.Restrict);
    }
}
