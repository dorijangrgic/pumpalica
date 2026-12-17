using FluentValidation;

namespace Pumpalica.Api.Features.Submissions.Confirm;

public sealed class ConfirmSubmissionRequestValidator : AbstractValidator<ConfirmSubmissionRequest>
{
    public ConfirmSubmissionRequestValidator()
    {
        RuleFor(x => x.VideoId).NotEmpty();
        RuleFor(x => x.AiResult).InclusiveBetween(0, 100_000).When(x => x.AiResult is not null);
        RuleFor(x => x.AiDetails).MaximumLength(20_000);
    }
}
