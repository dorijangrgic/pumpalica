using Pumpalica.Api.Domain.Entities;
using Pumpalica.Api.Domain.Enums;

namespace Pumpalica.Api.Features.Weeks.Shared;

public sealed record MySubmissionResponse(int Id, SubmissionStatus Status, int? AiResult, Verdict? AiVerdict, Verdict? FinalVerdict)
{
    public static MySubmissionResponse From(Submission submission) =>
        new(submission.Id, submission.Status, submission.AiResult, submission.AiVerdict, submission.FinalVerdict);
}
