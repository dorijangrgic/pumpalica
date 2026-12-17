using Microsoft.EntityFrameworkCore;
using Pumpalica.Api.Common;
using Pumpalica.Api.Domain.Common;
using Pumpalica.Api.Domain.Entities;
using Pumpalica.Api.Infrastructure.Persistence;

namespace Pumpalica.Api.Features.Invitations;

internal sealed class InvitationRepository(PumpalicaDbContext db) : IInvitationRepository
{
    public async Task<Result<Group>> GetGroupWithMembersAsync(int groupId, CancellationToken cancellationToken = default) =>
        await db.Set<Group>()
            .AsTracking()
            .Include(g => g.Members).ThenInclude(m => m.User)
            .SingleOrDefaultAsync(g => g.Id == groupId, cancellationToken) is { } group
            ? group
            : CommonErrors.GroupNotFound;

    public async Task<Result<Invitation>> GetByTokenHashAsync(string tokenHash, CancellationToken cancellationToken = default) =>
        await db.Set<Invitation>()
            .AsTracking()
            .Include(i => i.Group)
            .Include(i => i.InvitedBy)
            .SingleOrDefaultAsync(i => i.TokenHash == tokenHash, cancellationToken) is { } invitation
            ? invitation
            : InvitationErrors.NotFound;

    public async Task<IReadOnlyList<Invitation>> GetPendingForGroupAsync(int groupId, DateTime utcNow, CancellationToken cancellationToken = default) =>
        await db.Set<Invitation>()
            .AsTracking()
            .Include(i => i.InvitedBy)
            .Where(i => i.GroupId == groupId && i.AcceptedAt == null && i.RevokedAt == null && i.ExpiresAt > utcNow)
            .OrderByDescending(i => i.CreatedAt)
            .ToListAsync(cancellationToken);

    public async Task<Result<User>> GetUserByIdAsync(int userId, CancellationToken cancellationToken = default) =>
        await db.Set<User>().AsTracking().SingleOrDefaultAsync(u => u.Id == userId, cancellationToken) is { } user
            ? user
            : CommonErrors.UserNotFound;

    public Task<bool> UserExistsAsync(string email, CancellationToken cancellationToken = default) =>
        db.Set<User>().AnyAsync(u => u.Email == email, cancellationToken);

    public void Add(Invitation invitation) => db.Set<Invitation>().Add(invitation);
}
