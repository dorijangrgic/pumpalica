using Pumpalica.Api.Domain.Entities;

namespace Pumpalica.Api.Features.Invitations;

public interface IInvitationRepository
{
    /// <summary>Group with all memberships (also past ones) and their users.</summary>
    Task<Group?> GetGroupWithMembersAsync(int groupId, CancellationToken cancellationToken = default);

    /// <summary>Invitation with its group and inviter.</summary>
    Task<Invitation?> GetByTokenHashAsync(string tokenHash, CancellationToken cancellationToken = default);

    Task<List<Invitation>> GetPendingForGroupAsync(int groupId, DateTime utcNow, CancellationToken cancellationToken = default);

    /// <summary>Pending invitations of the group with their inviter, newest first.</summary>
    Task<List<Invitation>> GetPendingForGroupReadOnlyAsync(int groupId, DateTime utcNow, CancellationToken cancellationToken = default);

    Task<User?> GetUserByIdAsync(int userId, CancellationToken cancellationToken = default);

    Task<bool> UserExistsAsync(string email, CancellationToken cancellationToken = default);

    void Add(Invitation invitation);
}
