using FluentValidation;

namespace Pumpalica.Api.Features.Push.Unsubscribe;

public sealed class UnsubscribeRequestValidator : AbstractValidator<UnsubscribeRequest>
{
    public UnsubscribeRequestValidator() => RuleFor(x => x.Endpoint).NotEmpty();
}
