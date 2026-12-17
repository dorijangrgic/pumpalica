using Pumpalica.Api.Common;
using Pumpalica.Api.Features.Users.UpdateProfile;

namespace Pumpalica.Api.Features.Users;

public static class UserEndpoints
{
    public static void MapUserEndpoints(this IEndpointRouteBuilder app)
    {
        var group = app.MapGroup("/api/users/me").WithTags("Users").RequireAuthorization();

        group.MapGet("/", async (IUserService service, CancellationToken ct) =>
            (await service.GetProfileAsync(ct)).ToHttpResult());

        group.MapPatch("/", async (UpdateProfileRequest request, IUserService service, CancellationToken ct) =>
                (await service.UpdateProfileAsync(request, ct)).ToHttpResult())
            .Validate<UpdateProfileRequest>();

        app.MapGet("/api/users/lookup", async (string username, IUserService service, CancellationToken ct) =>
                (await service.LookupAsync(username, ct)).ToHttpResult())
            .WithTags("Users")
            .RequireAuthorization();
    }
}
