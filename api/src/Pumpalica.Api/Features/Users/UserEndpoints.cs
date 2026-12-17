using Pumpalica.Api.Common;

namespace Pumpalica.Api.Features.Users;

public static class UserEndpoints
{
    public static void MapUserEndpoints(this IEndpointRouteBuilder app)
    {
        var group = app.MapGroup("/api/users/me").WithTags("Users").RequireAuthorization();

        group.MapGet("/", async (HttpContext http, IUserService service, CancellationToken ct) =>
            (await service.GetProfileAsync(http.User.GetUserId(), ct)).ToHttpResult());

        group.MapPatch("/", async (UpdateProfileRequest request, HttpContext http, IUserService service, CancellationToken ct) =>
                (await service.UpdateProfileAsync(http.User.GetUserId(), request, ct)).ToHttpResult())
            .Validate<UpdateProfileRequest>();

        app.MapGet("/api/users/lookup", async (string username, IUserService service, CancellationToken ct) =>
                (await service.LookupAsync(username, ct)).ToHttpResult())
            .WithTags("Users")
            .RequireAuthorization();
    }
}
