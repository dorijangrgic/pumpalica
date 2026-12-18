using FluentValidation;
using Pumpalica.Api.Application.Validation;
using Pumpalica.Api.Features.Groups.Shared;

namespace Pumpalica.Api.Features.Groups.Update;

public sealed class UpdateGroupRequestValidator : AbstractValidator<UpdateGroupRequest>
{
    public UpdateGroupRequestValidator()
    {
        RuleFor(x => x.Name).NotEmpty().MaximumLength(GroupLimits.NameMaxLength).When(x => x.Name is not null);
        RuleFor(x => x.TimeZone).ValidOptionalTimeZone();
    }
}
