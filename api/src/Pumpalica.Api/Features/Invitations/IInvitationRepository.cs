using Pumpalica.Api.Domain.Common;
using Pumpalica.Api.Domain.Entities;

namespace Pumpalica.Api.Features.Invitations;

public interface IInvitationRepository
{
    Task<Result<Group>> GetGroupWithMembersAsync(int groupId, CancellationToken cancellationToken = default);

    Task<Result<Invitation>> GetByTokenHashAsync(string tokenHash, CancellationToken cancellationToken = default);

    Task<IReadOnlyList<Invitation>> GetPendingForGroupAsync(int groupId, DateTime utcNow, CancellationToken cancellationToken = default);

    Task<Result<User>> GetUserByIdAsync(int userId, CancellationToken cancellationToken = default);

    Task<bool> UserExistsAsync(string email, CancellationToken cancellationToken = default);

    void Add(Invitation invitation);
}
