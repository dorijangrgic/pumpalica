using Pumpalica.Api.Common;
using Pumpalica.Api.Features.Submissions.Confirm;
using Pumpalica.Api.Features.Submissions.CastVote;

namespace Pumpalica.Api.Features.Submissions;

public static class SubmissionEndpoints
{
    public static void MapSubmissionEndpoints(this IEndpointRouteBuilder app)
    {
        var group = app.MapGroup("/api").WithTags("Submissions").RequireAuthorization();

        group.MapPost("/challenges/{challengeId:int}/submissions", async (int challengeId, ISubmissionService service, CancellationToken ct) =>
            (await service.CreateUploadAsync(challengeId, ct)).ToHttpResult());

        group.MapPost("/submissions/{submissionId:int}/confirm", async (int submissionId, ConfirmSubmissionRequest request, ISubmissionService service, CancellationToken ct) =>
                (await service.ConfirmAsync(submissionId, request, ct)).ToHttpResult())
            .Validate<ConfirmSubmissionRequest>();

        group.MapGet("/submissions/{submissionId:int}", async (int submissionId, ISubmissionService service, CancellationToken ct) =>
            (await service.GetAsync(submissionId, ct)).ToHttpResult());

        group.MapGet("/submissions/{submissionId:int}/video-url", async (int submissionId, ISubmissionService service, CancellationToken ct) =>
            (await service.GetVideoUrlAsync(submissionId, ct)).ToHttpResult());

        group.MapPut("/submissions/{submissionId:int}/vote", async (int submissionId, VoteRequest request, ISubmissionService service, CancellationToken ct) =>
            (await service.VoteAsync(submissionId, request, ct)).ToHttpResult());

        group.MapGet("/groups/{groupId:int}/submissions/to-review", async (int groupId, ISubmissionService service, CancellationToken ct) =>
            (await service.GetToReviewAsync(groupId, ct)).ToHttpResult());
    }
}
