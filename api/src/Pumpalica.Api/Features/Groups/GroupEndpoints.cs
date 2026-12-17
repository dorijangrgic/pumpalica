using Pumpalica.Api.Common;
using Pumpalica.Api.Features.Invitations;

namespace Pumpalica.Api.Features.Groups;

public static class GroupEndpoints
{
    public static void MapGroupEndpoints(this IEndpointRouteBuilder app)
    {
        var group = app.MapGroup("/api/groups").WithTags("Groups").RequireAuthorization();

        group.MapPost("/", async (CreateGroupRequest request, HttpContext http, IGroupService service, CancellationToken ct) =>
                (await service.CreateAsync(http.User.GetUserId(), request, ct))
                    .ToHttpResult(created => Results.Created($"/api/groups/{created.Id}", created)))
            .Validate<CreateGroupRequest>();

        group.MapGet("/", async (HttpContext http, IGroupService service, CancellationToken ct) =>
            (await service.GetMineAsync(http.User.GetUserId(), ct)).ToHttpResult());

        group.MapGet("/{groupId:int}", async (int groupId, HttpContext http, IGroupService service, CancellationToken ct) =>
            (await service.GetAsync(http.User.GetUserId(), groupId, ct)).ToHttpResult());

        group.MapPatch("/{groupId:int}", async (int groupId, UpdateGroupRequest request, HttpContext http, IGroupService service, CancellationToken ct) =>
                (await service.UpdateAsync(http.User.GetUserId(), groupId, request, ct)).ToHttpResult())
            .Validate<UpdateGroupRequest>();

        group.MapDelete("/{groupId:int}", async (int groupId, HttpContext http, IGroupService service, CancellationToken ct) =>
            (await service.DeleteAsync(http.User.GetUserId(), groupId, ct)).ToHttpResult());

        group.MapPost("/{groupId:int}/members", async (int groupId, AddMembersRequest request, HttpContext http, IGroupService service, CancellationToken ct) =>
                (await service.AddMembersAsync(http.User.GetUserId(), groupId, request, ct)).ToHttpResult())
            .Validate<AddMembersRequest>();

        group.MapDelete("/{groupId:int}/members/{userId:int}", async (int groupId, int userId, HttpContext http, IGroupService service, CancellationToken ct) =>
            (await service.RemoveMemberAsync(http.User.GetUserId(), groupId, userId, ct)).ToHttpResult());

        group.MapPost("/{groupId:int}/invitations", async (int groupId, CreateInvitationRequest request, HttpContext http, IInvitationService service, CancellationToken ct) =>
                (await service.InviteAsync(http.User.GetUserId(), groupId, request, ct)).ToHttpResult())
            .Validate<CreateInvitationRequest>()
            .WithTags("Invitations");

        group.MapGet("/{groupId:int}/invitations", async (int groupId, HttpContext http, IInvitationService service, CancellationToken ct) =>
                (await service.GetPendingAsync(http.User.GetUserId(), groupId, ct)).ToHttpResult())
            .WithTags("Invitations");
    }
}
