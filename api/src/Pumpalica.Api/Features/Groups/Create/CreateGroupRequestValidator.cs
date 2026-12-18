using FluentValidation;
using Pumpalica.Api.Application.Validation;
using Pumpalica.Api.Features.Groups.Shared;

namespace Pumpalica.Api.Features.Groups.Create;

public sealed class CreateGroupRequestValidator : AbstractValidator<CreateGroupRequest>
{
    public CreateGroupRequestValidator()
    {
        RuleFor(x => x.Name).NotEmpty().MaximumLength(GroupLimits.NameMaxLength);
        RuleFor(x => x.TimeZone).ValidOptionalTimeZone();
        RuleFor(x => x.Usernames).Must(u => u!.Count <= GroupLimits.MaxPerRequest).When(x => x.Usernames is not null)
            .WithMessage($"Najviše {GroupLimits.MaxPerRequest} korisnika odjednom.");
        RuleForEach(x => x.Usernames).NotEmpty().MaximumLength(UsernameRules.MaxLength);
        RuleFor(x => x.InviteEmails).Must(e => e!.Count <= GroupLimits.MaxPerRequest).When(x => x.InviteEmails is not null)
            .WithMessage($"Najviše {GroupLimits.MaxPerRequest} pozivnica odjednom.");
        RuleForEach(x => x.InviteEmails).NotEmpty().EmailAddress().MaximumLength(256);
    }
}
