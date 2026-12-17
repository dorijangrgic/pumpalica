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

    public void Add(Group group) => db.Set<Group>().Add(group);
}
