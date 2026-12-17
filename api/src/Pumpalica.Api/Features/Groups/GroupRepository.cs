using Microsoft.EntityFrameworkCore;
using Pumpalica.Api.Common;
using Pumpalica.Api.Domain.Common;
using Pumpalica.Api.Domain.Entities;
using Pumpalica.Api.Infrastructure.Persistence;

namespace Pumpalica.Api.Features.Groups;

internal sealed class GroupRepository(PumpalicaDbContext db) : IGroupRepository
{
    public async Task<Result<Group>> GetWithMembersAsync(int groupId, CancellationToken cancellationToken = default) =>
        await db.Set<Group>()
            .AsTracking()
            .Include(g => g.Members).ThenInclude(m => m.User)
            .SingleOrDefaultAsync(g => g.Id == groupId, cancellationToken) is { } group
            ? group
            : CommonErrors.GroupNotFound;

    public async Task<IReadOnlyList<GroupMember>> GetMembershipsOfUserAsync(int userId, CancellationToken cancellationToken = default) =>
        await db.Set<GroupMember>()
            .Include(m => m.Group)
            .Where(m => m.UserId == userId && m.LeftAt == null)
            .ToListAsync(cancellationToken);

    public async Task<IReadOnlyDictionary<int, int>> CountActiveMembersAsync(IReadOnlyCollection<int> groupIds, CancellationToken cancellationToken = default) =>
        await db.Set<GroupMember>()
            .Where(m => groupIds.Contains(m.GroupId) && m.LeftAt == null)
            .GroupBy(m => m.GroupId)
            .Select(g => new { GroupId = g.Key, Count = g.Count() })
            .ToDictionaryAsync(g => g.GroupId, g => g.Count, cancellationToken);

    public async Task<IReadOnlyList<User>> GetUsersByUsernamesAsync(IReadOnlyCollection<string> usernames, CancellationToken cancellationToken = default) =>
        await db.Set<User>().AsTracking().Where(u => usernames.Contains(u.Username)).ToListAsync(cancellationToken);

    public async Task<IReadOnlyList<Guid>> GetVideoIdsAsync(int groupId, CancellationToken cancellationToken = default)
    {
        var videos = await db.Set<Submission>()
            .Where(s => s.Challenge.Week.GroupId == groupId)
            .Select(s => new { s.VideoId, s.PendingVideoId })
            .ToListAsync(cancellationToken);

        return videos
            .SelectMany(v => new[] { v.VideoId, v.PendingVideoId })
            .OfType<Guid>()
            .Distinct()
            .ToList();
    }

    public void Add(Group group) => db.Set<Group>().Add(group);

    public async Task RemoveAsync(Group group, CancellationToken cancellationToken = default)
    {
        var points = await db.Set<Point>().AsTracking().Where(p => p.GroupId == group.Id).ToListAsync(cancellationToken);
        db.Set<Point>().RemoveRange(points);
        db.Set<Group>().Remove(group);
    }
}
