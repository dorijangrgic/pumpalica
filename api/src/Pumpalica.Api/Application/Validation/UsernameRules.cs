using FluentValidation;

namespace Pumpalica.Api.Application.Validation;

public static class UsernameRules
{
    public const int MinLength = 3;
    public const int MaxLength = 20;

    /// <summary>
    /// Usernames are unique and can be used to log in, so they cannot contain '@' (that would look like an
    /// e-mail) or whitespace.
    /// </summary>
    public static IRuleBuilderOptions<T, string> ValidUsername<T>(this IRuleBuilder<T, string> rule) =>
        rule.NotEmpty()
            .Must(u => u.Trim().Length is >= MinLength and <= MaxLength)
            .WithMessage($"Korisničko ime mora imati {MinLength} do {MaxLength} znakova.")
            .Must(u => !u.Trim().Any(c => c == '@' || char.IsWhiteSpace(c)))
            .WithMessage("Korisničko ime ne smije sadržavati razmake ni znak @.");
}
