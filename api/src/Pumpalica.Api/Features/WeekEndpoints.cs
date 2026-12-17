using Pumpalica.Api.Common;
using Pumpalica.Application.Features.Weeks;
using Pumpalica.Domain.Rules;

namespace Pumpalica.Api.Features;

public static class WeekEndpoints
{
    public static void MapWeekEndpoints(this IEndpointRouteBuilder app)
    {
        app.MapGet("/api/exercises", () => Results.Ok(ExerciseCatalog.All))
            .WithTags("Weeks")
            .AllowAnonymous();

        var groupScoped = app.MapGroup("/api/groups/{groupId:int}").WithTags("Weeks").RequireAuthorization();

        groupScoped.MapPost("/weeks", async (int groupId, SaveWeekRequest request, HttpContext http, IWeekService service, CancellationToken ct) =>
                (await service.CreateAsync(http.User.GetUserId(), groupId, request, ct))
                    .ToHttpResult(created => Results.Created($"/api/weeks/{created.Id}", created)))
            .Validate<SaveWeekRequest>();

        groupScoped.MapGet("/weeks", async (int groupId, HttpContext http, IWeekService service, CancellationToken ct) =>
            (await service.GetForGroupAsync(http.User.GetUserId(), groupId, ct)).ToHttpResult());

        groupScoped.MapGet("/today", async (int groupId, HttpContext http, IWeekService service, CancellationToken ct) =>
            (await service.GetTodayAsync(http.User.GetUserId(), groupId, ct)).ToHttpResult());

        var weeks = app.MapGroup("/api/weeks/{weekId:int}").WithTags("Weeks").RequireAuthorization();

        weeks.MapGet("/", async (int weekId, HttpContext http, IWeekService service, CancellationToken ct) =>
            (await service.GetAsync(http.User.GetUserId(), weekId, ct)).ToHttpResult());

        weeks.MapPut("/", async (int weekId, SaveWeekRequest request, HttpContext http, IWeekService service, CancellationToken ct) =>
                (await service.UpdateAsync(http.User.GetUserId(), weekId, request, ct)).ToHttpResult())
            .Validate<SaveWeekRequest>();

        weeks.MapPost("/publish", async (int weekId, HttpContext http, IWeekService service, CancellationToken ct) =>
            (await service.PublishAsync(http.User.GetUserId(), weekId, ct)).ToHttpResult());

        weeks.MapDelete("/", async (int weekId, HttpContext http, IWeekService service, CancellationToken ct) =>
            (await service.DeleteAsync(http.User.GetUserId(), weekId, ct)).ToHttpResult());

        weeks.MapGet("/results", async (int weekId, HttpContext http, IWeekService service, CancellationToken ct) =>
            (await service.GetResultsAsync(http.User.GetUserId(), weekId, ct)).ToHttpResult());
    }
}
