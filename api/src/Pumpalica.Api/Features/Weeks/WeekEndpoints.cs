using Pumpalica.Api.Common;
using Pumpalica.Api.Domain.Rules;
using Pumpalica.Api.Features.Weeks.Save;

namespace Pumpalica.Api.Features.Weeks;

public static class WeekEndpoints
{
    public static void MapWeekEndpoints(this IEndpointRouteBuilder app)
    {
        app.MapGet("/api/exercises", () => Results.Ok(ExerciseCatalog.All))
            .WithTags("Weeks")
            .AllowAnonymous();

        var groupScoped = app.MapGroup("/api/groups/{groupId:int}").WithTags("Weeks").RequireAuthorization();

        groupScoped.MapPost("/weeks", async (int groupId, SaveWeekRequest request, IWeekService service, CancellationToken ct) =>
                (await service.CreateAsync(groupId, request, ct))
                    .ToHttpResult(created => Results.Created($"/api/weeks/{created.Id}", created)))
            .Validate<SaveWeekRequest>();

        groupScoped.MapGet("/weeks", async (int groupId, IWeekService service, CancellationToken ct) =>
            (await service.GetForGroupAsync(groupId, ct)).ToHttpResult());

        groupScoped.MapGet("/today", async (int groupId, IWeekService service, CancellationToken ct) =>
            (await service.GetTodayAsync(groupId, ct)).ToHttpResult());

        var weeks = app.MapGroup("/api/weeks/{weekId:int}").WithTags("Weeks").RequireAuthorization();

        weeks.MapGet("/", async (int weekId, IWeekService service, CancellationToken ct) =>
            (await service.GetAsync(weekId, ct)).ToHttpResult());

        weeks.MapPut("/", async (int weekId, SaveWeekRequest request, IWeekService service, CancellationToken ct) =>
                (await service.UpdateAsync(weekId, request, ct)).ToHttpResult())
            .Validate<SaveWeekRequest>();

        weeks.MapPost("/publish", async (int weekId, IWeekService service, CancellationToken ct) =>
            (await service.PublishAsync(weekId, ct)).ToHttpResult());

        weeks.MapDelete("/", async (int weekId, IWeekService service, CancellationToken ct) =>
            (await service.DeleteAsync(weekId, ct)).ToHttpResult());

        weeks.MapGet("/results", async (int weekId, IWeekService service, CancellationToken ct) =>
            (await service.GetResultsAsync(weekId, ct)).ToHttpResult());
    }
}
