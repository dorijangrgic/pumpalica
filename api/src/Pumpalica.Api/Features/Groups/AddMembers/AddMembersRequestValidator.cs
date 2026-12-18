using FluentValidation;
using Pumpalica.Api.Application.Validation;
using Pumpalica.Api.Features.Groups.Shared;

namespace Pumpalica.Api.Features.Groups.AddMembers;

public sealed class AddMembersRequestValidator : AbstractValidator<AddMembersRequest>
{
    public AddMembersRequestValidator()
    {
        RuleFor(x => x.Usernames).NotEmpty().Must(u => u.Count <= GroupLimits.MaxPerRequest)
            .WithMessage($"Najviše {GroupLimits.MaxPerRequest} korisnika odjednom.");
        RuleForEach(x => x.Usernames).NotEmpty().MaximumLength(UsernameRules.MaxLength);
    }
}
