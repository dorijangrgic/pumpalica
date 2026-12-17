using Pumpalica.Domain.Common;
using Pumpalica.Domain.Entities;

namespace Pumpalica.Application.Features.Groups;

public interface IGroupRepository
{
    /// <summary>Group with its active members and their users.</summary>
    Task<Result<Group>> GetWithMembersAsync(int groupId, CancellationToken cancellationToken = default);

    Task<IReadOnlyList<GroupMember>> GetMembershipsOfUserAsync(int userId, CancellationToken cancellationToken = default);

    Task<IReadOnlyDictionary<int, int>> CountActiveMembersAsync(IReadOnlyCollection<int> groupIds, CancellationToken cancellationToken = default);

    void Add(Group group);
}
