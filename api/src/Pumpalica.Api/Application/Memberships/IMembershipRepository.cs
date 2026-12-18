using Pumpalica.Api.Domain.Entities;

namespace Pumpalica.Api.Application.Memberships;

/// <summary>Shared by every slice that has to check who belongs to a group.</summary>
public interface IMembershipRepository
{
    Task<GroupMember?> GetActiveReadOnlyAsync(int groupId, int userId, CancellationToken cancellationToken = default);

    Task<List<int>> GetActiveMemberIdsAsync(int groupId, CancellationToken cancellationToken = default);
}
