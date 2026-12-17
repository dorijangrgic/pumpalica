using Pumpalica.Api.Common;
using Pumpalica.Api.Features.Groups.AddMembers;
using Pumpalica.Api.Features.Groups.Create;
using Pumpalica.Api.Features.Groups.Update;
using Pumpalica.Api.Features.Invitations;
using Pumpalica.Api.Features.Invitations.Invite;

namespace Pumpalica.Api.Features.Groups;

public static class GroupEndpoints
{
    public static void MapGroupEndpoints(this IEndpointRouteBuilder app)
    {
        var group = app.MapGroup("/api/groups").WithTags("Groups").RequireAuthorization();

        group.MapPost("/", async (CreateGroupRequest request, IGroupService service, CancellationToken ct) =>
                (await service.CreateAsync(request, ct))
                    .ToHttpResult(created => Results.Created($"/api/groups/{created.Id}", created)))
            .Validate<CreateGroupRequest>();

        group.MapGet("/", async (IGroupService service, CancellationToken ct) =>
            (await service.GetMineAsync(ct)).ToHttpResult());

        group.MapGet("/{groupId:int}", async (int groupId, IGroupService service, CancellationToken ct) =>
            (await service.GetAsync(groupId, ct)).ToHttpResult());

        group.MapPatch("/{groupId:int}", async (int groupId, UpdateGroupRequest request, IGroupService service, CancellationToken ct) =>
                (await service.UpdateAsync(groupId, request, ct)).ToHttpResult())
            .Validate<UpdateGroupRequest>();

        group.MapDelete("/{groupId:int}", async (int groupId, IGroupService service, CancellationToken ct) =>
            (await service.DeleteAsync(groupId, ct)).ToHttpResult());

        group.MapPost("/{groupId:int}/members", async (int groupId, AddMembersRequest request, IGroupService service, CancellationToken ct) =>
                (await service.AddMembersAsync(groupId, request, ct)).ToHttpResult())
            .Validate<AddMembersRequest>();

        group.MapDelete("/{groupId:int}/members/{userId:int}", async (int groupId, int userId, IGroupService service, CancellationToken ct) =>
            (await service.RemoveMemberAsync(groupId, userId, ct)).ToHttpResult());

        group.MapPost("/{groupId:int}/invitations", async (int groupId, CreateInvitationRequest request, IInvitationService service, CancellationToken ct) =>
                (await service.InviteAsync(groupId, request, ct)).ToHttpResult())
            .Validate<CreateInvitationRequest>()
            .WithTags("Invitations");

        group.MapGet("/{groupId:int}/invitations", async (int groupId, IInvitationService service, CancellationToken ct) =>
                (await service.GetPendingAsync(groupId, ct)).ToHttpResult())
            .WithTags("Invitations");
    }
}
