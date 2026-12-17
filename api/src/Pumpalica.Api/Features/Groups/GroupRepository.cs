using Microsoft.EntityFrameworkCore;
using Pumpalica.Api.Domain.Entities;
using Pumpalica.Api.Infrastructure.Persistence;

namespace Pumpalica.Api.Features.Groups;

internal sealed class GroupRepository(PumpalicaDbContext db) : IGroupRepository
{
    public Task<Group?> GetWithMembersAsync(int groupId, CancellationToken cancellationToken = default) =>
        WithMembers().AsTracking().SingleOrDefaultAsync(g => g.Id == groupId, cancellationToken);

    public Task<Group?> GetWithMembersReadOnlyAsync(int groupId, CancellationToken cancellationToken = default) =>
        WithMembers().SingleOrDefaultAsync(g => g.Id == groupId, cancellationToken);

    public Task<List<GroupMember>> GetMembershipsOfUserReadOnlyAsync(int userId, CancellationToken cancellationToken = default) =>
        db.Set<GroupMember>()
            .Include(m => m.Group)
            .Where(m => m.UserId == userId && m.LeftAt == null)
            .ToListAsync(cancellationToken);

    public Task<Dictionary<int, int>> CountActiveMembersAsync(IReadOnlyCollection<int> groupIds, CancellationToken cancellationToken = default) =>
        db.Set<GroupMember>()
            .Where(m => groupIds.Contains(m.GroupId) && m.LeftAt == null)
            .GroupBy(m => m.GroupId)
            .Select(g => new { GroupId = g.Key, Count = g.Count() })
            .ToDictionaryAsync(g => g.GroupId, g => g.Count, cancellationToken);

    public Task<List<User>> GetUsersByUsernamesAsync(IReadOnlyCollection<string> usernames, CancellationToken cancellationToken = default) =>
        db.Set<User>().AsTracking().Where(u => usernames.Contains(u.Username)).ToListAsync(cancellationToken);

    public Task<List<Guid>> GetVideoIdsAsync(int groupId, CancellationToken cancellationToken = default)
    {
        var submissions = db.Set<Submission>().Where(s => s.Challenge.Week.GroupId == groupId);
        return submissions.Where(s => s.VideoId != null).Select(s => s.VideoId!.Value)
            .Union(submissions.Where(s => s.PendingVideoId != null).Select(s => s.PendingVideoId!.Value))
            .ToListAsync(cancellationToken);
    }

    public void Add(Group group) => db.Set<Group>().Add(group);

    public async Task RemoveAsync(Group group, CancellationToken cancellationToken = default)
    {
        var points = await db.Set<Point>().AsTracking().Where(p => p.GroupId == group.Id).ToListAsync(cancellationToken);
        db.Set<Point>().RemoveRange(points);
        db.Set<Group>().Remove(group);
    }

    private IQueryable<Group> WithMembers() =>
        db.Set<Group>().Include(g => g.Members).ThenInclude(m => m.User);
}
