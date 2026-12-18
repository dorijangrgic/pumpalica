using FluentValidation;
using Pumpalica.Api.Application.Validation;

namespace Pumpalica.Api.Features.Users.UpdateProfile;

public sealed class UpdateProfileRequestValidator : AbstractValidator<UpdateProfileRequest>
{
    public UpdateProfileRequestValidator()
    {
        RuleFor(x => x.Username!).ValidUsername().When(x => x.Username is not null);
        RuleFor(x => x.TimeZone).ValidOptionalTimeZone();
    }
}
