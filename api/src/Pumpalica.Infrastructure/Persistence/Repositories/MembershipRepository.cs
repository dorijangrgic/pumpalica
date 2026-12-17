using Pumpalica.Application.Common;
using Pumpalica.Domain.Entities;
using Microsoft.EntityFrameworkCore;

namespace Pumpalica.Infrastructure.Persistence.Repositories;

internal sealed class MembershipRepository(PumpalicaDbContext db) : IMembershipRepository
{
    public Task<GroupMember?> GetActiveAsync(int groupId, int userId, CancellationToken cancellationToken = default) =>
        db.GroupMembers.SingleOrDefaultAsync(m => m.GroupId == groupId && m.UserId == userId && m.LeftAt == null, cancellationToken);

    public async Task<IReadOnlyList<int>> GetActiveMemberIdsAsync(int groupId, CancellationToken cancellationToken = default) =>
        await db.GroupMembers
            .Where(m => m.GroupId == groupId && m.LeftAt == null)
            .Select(m => m.UserId)
            .ToListAsync(cancellationToken);
}
