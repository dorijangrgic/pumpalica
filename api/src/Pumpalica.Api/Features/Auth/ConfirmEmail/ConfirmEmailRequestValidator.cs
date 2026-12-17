using FluentValidation;

namespace Pumpalica.Api.Features.Auth.ConfirmEmail;

public sealed class ConfirmEmailRequestValidator : AbstractValidator<ConfirmEmailRequest>
{
    public ConfirmEmailRequestValidator() => RuleFor(x => x.Token).NotEmpty();
}
