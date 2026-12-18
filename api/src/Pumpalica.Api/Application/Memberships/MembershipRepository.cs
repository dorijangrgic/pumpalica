using Microsoft.EntityFrameworkCore;
using Pumpalica.Api.Domain.Entities;
using Pumpalica.Api.Infrastructure.Persistence;

namespace Pumpalica.Api.Application.Memberships;

internal sealed class MembershipRepository(PumpalicaDbContext db) : IMembershipRepository
{
    public Task<GroupMember?> GetActiveReadOnlyAsync(int groupId, int userId, CancellationToken cancellationToken = default) =>
        db.Set<GroupMember>().SingleOrDefaultAsync(m => m.GroupId == groupId && m.UserId == userId && m.LeftAt == null, cancellationToken);

    public Task<List<int>> GetActiveMemberIdsAsync(int groupId, CancellationToken cancellationToken = default) =>
        db.Set<GroupMember>()
            .Where(m => m.GroupId == groupId && m.LeftAt == null)
            .Select(m => m.UserId)
            .ToListAsync(cancellationToken);
}
