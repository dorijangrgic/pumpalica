using Pumpalica.Api.Domain.Common;
using Pumpalica.Api.Features.Invitations.Accept;
using Pumpalica.Api.Features.Invitations.Invite;
using Pumpalica.Api.Features.Invitations.Preview;
using Pumpalica.Api.Features.Invitations.Shared;

namespace Pumpalica.Api.Features.Invitations;

public interface IInvitationService
{
    Task<Result<InvitationResponse>> InviteAsync(int groupId, CreateInvitationRequest request, CancellationToken cancellationToken);
    Task<Result<IReadOnlyList<InvitationResponse>>> GetPendingAsync(int groupId, CancellationToken cancellationToken);
    Task<Result<InvitationPreviewResponse>> PreviewAsync(string token, CancellationToken cancellationToken);
    Task<Result<AcceptInvitationResponse>> AcceptAsync(string token, CancellationToken cancellationToken);
}
