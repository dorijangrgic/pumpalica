using Pumpalica.Api.Domain.Common;
using Pumpalica.Api.Features.Groups.AddMembers;
using Pumpalica.Api.Features.Groups.Create;
using Pumpalica.Api.Features.Groups.GetMine;
using Pumpalica.Api.Features.Groups.Shared;
using Pumpalica.Api.Features.Groups.Update;

namespace Pumpalica.Api.Features.Groups;

public interface IGroupService
{
    Task<Result<GroupDetailsResponse>> CreateAsync(CreateGroupRequest request, CancellationToken cancellationToken);
    Task<Result<IReadOnlyList<GroupSummaryResponse>>> GetMineAsync(CancellationToken cancellationToken);
    Task<Result<GroupDetailsResponse>> GetAsync(int groupId, CancellationToken cancellationToken);
    Task<Result<GroupDetailsResponse>> UpdateAsync(int groupId, UpdateGroupRequest request, CancellationToken cancellationToken);
    Task<Result<GroupDetailsResponse>> AddMembersAsync(int groupId, AddMembersRequest request, CancellationToken cancellationToken);
    Task<Result> RemoveMemberAsync(int groupId, int memberUserId, CancellationToken cancellationToken);
    Task<Result> DeleteAsync(int groupId, CancellationToken cancellationToken);
}
