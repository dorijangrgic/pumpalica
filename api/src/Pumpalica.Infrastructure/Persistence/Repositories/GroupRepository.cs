using Pumpalica.Application.Common;
using Pumpalica.Application.Features.Groups;
using Pumpalica.Domain.Common;
using Pumpalica.Domain.Entities;
using Microsoft.EntityFrameworkCore;

namespace Pumpalica.Infrastructure.Persistence.Repositories;

internal sealed class GroupRepository(PumpalicaDbContext db) : IGroupRepository
{
    public async Task<Result<Group>> GetWithMembersAsync(int groupId, CancellationToken cancellationToken = default) =>
        await db.Groups
            .Include(g => g.Members).ThenInclude(m => m.User)
            .SingleOrDefaultAsync(g => g.Id == groupId, cancellationToken) is { } group
            ? group
            : CommonErrors.GroupNotFound;

    public async Task<IReadOnlyList<GroupMember>> GetMembershipsOfUserAsync(int userId, CancellationToken cancellationToken = default) =>
        await db.GroupMembers
            .AsNoTracking()
            .Include(m => m.Group)
            .Where(m => m.UserId == userId && m.LeftAt == null)
            .ToListAsync(cancellationToken);

    public async Task<IReadOnlyDictionary<int, int>> CountActiveMembersAsync(IReadOnlyCollection<int> groupIds, CancellationToken cancellationToken = default) =>
        await db.GroupMembers
            .Where(m => groupIds.Contains(m.GroupId) && m.LeftAt == null)
            .GroupBy(m => m.GroupId)
            .Select(g => new { GroupId = g.Key, Count = g.Count() })
            .ToDictionaryAsync(g => g.GroupId, g => g.Count, cancellationToken);

    public void Add(Group group) => db.Groups.Add(group);
}
