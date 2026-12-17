using Pumpalica.Api.Common;
using Pumpalica.Application.Features.Submissions;

namespace Pumpalica.Api.Features;

public static class SubmissionEndpoints
{
    public static void MapSubmissionEndpoints(this IEndpointRouteBuilder app)
    {
        var group = app.MapGroup("/api").WithTags("Submissions").RequireAuthorization();

        group.MapPost("/challenges/{challengeId:int}/submissions", async (int challengeId, HttpContext http, ISubmissionService service, CancellationToken ct) =>
            (await service.CreateUploadAsync(http.User.GetUserId(), challengeId, ct)).ToHttpResult());

        group.MapPost("/submissions/{submissionId:int}/confirm", async (int submissionId, ConfirmSubmissionRequest request, HttpContext http, ISubmissionService service, CancellationToken ct) =>
                (await service.ConfirmAsync(http.User.GetUserId(), submissionId, request, ct)).ToHttpResult())
            .Validate<ConfirmSubmissionRequest>();

        group.MapGet("/submissions/{submissionId:int}", async (int submissionId, HttpContext http, ISubmissionService service, CancellationToken ct) =>
            (await service.GetAsync(http.User.GetUserId(), submissionId, ct)).ToHttpResult());

        group.MapGet("/submissions/{submissionId:int}/video-url", async (int submissionId, HttpContext http, ISubmissionService service, CancellationToken ct) =>
            (await service.GetVideoUrlAsync(http.User.GetUserId(), submissionId, ct)).ToHttpResult());

        group.MapPut("/submissions/{submissionId:int}/vote", async (int submissionId, VoteRequest request, HttpContext http, ISubmissionService service, CancellationToken ct) =>
            (await service.VoteAsync(http.User.GetUserId(), submissionId, request, ct)).ToHttpResult());

        group.MapGet("/groups/{groupId:int}/submissions/to-review", async (int groupId, HttpContext http, ISubmissionService service, CancellationToken ct) =>
            (await service.GetToReviewAsync(http.User.GetUserId(), groupId, ct)).ToHttpResult());
    }
}
