using FluentValidation;
using Pumpalica.Api.Domain.Entities;
using Pumpalica.Api.Domain.Enums;

namespace Pumpalica.Api.Features.Weeks.Save;

public sealed class SaveWeekRequestValidator : AbstractValidator<SaveWeekRequest>
{
    public SaveWeekRequestValidator()
    {
        RuleFor(x => x.Days)
            .NotNull()
            .Must(days => days.Count == Week.Days).WithMessage($"Tjedan mora imati točno {Week.Days} dana.")
            .Must(days => days.Select(d => d.DayIndex).Order().SequenceEqual(Enumerable.Range(0, Week.Days)))
            .WithMessage("Dani moraju imati indekse 0-6, svaki točno jednom.");

        RuleForEach(x => x.Days).ChildRules(day =>
        {
            day.RuleFor(d => d.ExerciseType).IsInEnum();
            day.RuleFor(d => d.Unit).IsInEnum();
            day.RuleFor(d => d.Target).InclusiveBetween(1, 10_000);
            day.RuleFor(d => d.Title).MaximumLength(80);
            day.RuleFor(d => d.Title).NotEmpty()
                .When(d => d.ExerciseType == ExerciseType.Custom)
                .WithMessage("Vlastita vježba mora imati naziv.");
        });
    }
}
