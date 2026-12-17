using Pumpalica.Api.Domain.Entities;

namespace Pumpalica.Api.Features.Groups;

public interface IGroupRepository
{
    /// <summary>Group with all memberships (also past ones) and their users.</summary>
    Task<Group?> GetWithMembersAsync(int groupId, CancellationToken cancellationToken = default);

    /// <inheritdoc cref="GetWithMembersAsync"/>
    Task<Group?> GetWithMembersReadOnlyAsync(int groupId, CancellationToken cancellationToken = default);

    /// <summary>Active memberships of the user with their groups.</summary>
    Task<List<GroupMember>> GetMembershipsOfUserReadOnlyAsync(int userId, CancellationToken cancellationToken = default);

    Task<Dictionary<int, int>> CountActiveMembersAsync(IReadOnlyCollection<int> groupIds, CancellationToken cancellationToken = default);

    /// <summary>Users with these usernames (case-insensitive); unknown usernames are simply missing.</summary>
    Task<List<User>> GetUsersByUsernamesAsync(IReadOnlyCollection<string> usernames, CancellationToken cancellationToken = default);

    /// <summary>Blob names of every video uploaded in the group, so they can be removed with it.</summary>
    Task<List<Guid>> GetVideoIdsAsync(int groupId, CancellationToken cancellationToken = default);

    void Add(Group group);

    /// <summary>
    /// Marks the group for deletion. Points are removed explicitly (they only restrict); weeks, challenges,
    /// submissions, votes, members and invitations go by database cascade.
    /// </summary>
    Task RemoveAsync(Group group, CancellationToken cancellationToken = default);
}
