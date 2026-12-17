using Pumpalica.Domain.Entities;

namespace Pumpalica.Application.Common;

/// <summary>Shared by every slice that has to check who belongs to a group.</summary>
public interface IMembershipRepository
{
    Task<GroupMember?> GetActiveAsync(int groupId, int userId, CancellationToken cancellationToken = default);

    Task<IReadOnlyList<int>> GetActiveMemberIdsAsync(int groupId, CancellationToken cancellationToken = default);
}
