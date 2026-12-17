using Microsoft.EntityFrameworkCore;
using Pumpalica.Api.Domain.Entities;
using Pumpalica.Api.Infrastructure.Persistence;

namespace Pumpalica.Api.Features.Invitations;

internal sealed class InvitationRepository(PumpalicaDbContext db) : IInvitationRepository
{
    public Task<Group?> GetGroupWithMembersAsync(int groupId, CancellationToken cancellationToken = default) =>
        db.Set<Group>()
            .AsTracking()
            .Include(g => g.Members).ThenInclude(m => m.User)
            .SingleOrDefaultAsync(g => g.Id == groupId, cancellationToken);

    public Task<Invitation?> GetByTokenHashAsync(string tokenHash, CancellationToken cancellationToken = default) =>
        db.Set<Invitation>()
            .AsTracking()
            .Include(i => i.Group)
            .Include(i => i.InvitedBy)
            .SingleOrDefaultAsync(i => i.TokenHash == tokenHash, cancellationToken);

    public Task<List<Invitation>> GetPendingForGroupAsync(int groupId, DateTime utcNow, CancellationToken cancellationToken = default) =>
        Pending(groupId, utcNow).AsTracking().ToListAsync(cancellationToken);

    public Task<List<Invitation>> GetPendingForGroupReadOnlyAsync(int groupId, DateTime utcNow, CancellationToken cancellationToken = default) =>
        Pending(groupId, utcNow)
            .Include(i => i.InvitedBy)
            .OrderByDescending(i => i.CreatedAt)
            .ToListAsync(cancellationToken);

    public Task<User?> GetUserByIdAsync(int userId, CancellationToken cancellationToken = default) =>
        db.Set<User>().AsTracking().SingleOrDefaultAsync(u => u.Id == userId, cancellationToken);

    public Task<bool> UserExistsAsync(string email, CancellationToken cancellationToken = default) =>
        db.Set<User>().AnyAsync(u => u.Email == email, cancellationToken);

    public void Add(Invitation invitation) => db.Set<Invitation>().Add(invitation);

    private IQueryable<Invitation> Pending(int groupId, DateTime utcNow) =>
        db.Set<Invitation>()
            .Where(i => i.GroupId == groupId && i.AcceptedAt == null && i.RevokedAt == null && i.ExpiresAt > utcNow);
}
