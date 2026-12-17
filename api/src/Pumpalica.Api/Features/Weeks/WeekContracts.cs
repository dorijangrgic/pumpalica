using FluentValidation;
using Pumpalica.Api.Domain.Entities;
using Pumpalica.Api.Domain.Enums;

namespace Pumpalica.Api.Features.Weeks;

public sealed record ChallengeInput(int DayIndex, ExerciseType ExerciseType, int Target, string? Title, ExerciseUnit? Unit);

/// <param name="StartDate">First day of the week in the group's calendar, picked from a list in the app; stored as UTC.</param>
public sealed record SaveWeekRequest(DateOnly StartDate, IReadOnlyList<ChallengeInput> Days);

public sealed record ChallengeResponse(
    int Id,
    int DayIndex,
    DateTime StartsAt,
    DateTime EndsAt,
    ExerciseType ExerciseType,
    string Title,
    int Target,
    ExerciseUnit Unit,
    MySubmissionResponse? MySubmission);

public sealed record MySubmissionResponse(int Id, SubmissionStatus Status, int? AiResult, Verdict? AiVerdict, Verdict? FinalVerdict);

public sealed record WeekSummaryResponse(int Id, DateTime StartsAt, DateTime EndsAt, WeekStatus Status, int CreatedById, string CreatedBy);

public sealed record WeekDetailsResponse(
    int Id,
    int GroupId,
    DateTime StartsAt,
    DateTime EndsAt,
    WeekStatus Status,
    int CreatedById,
    string CreatedBy,
    IReadOnlyList<ChallengeResponse> Days);

public sealed record MemberTodayResponse(int UserId, string Username, bool DoneToday);

/// <param name="DeadlineAt">When today's challenge closes (UTC); null when there is no challenge today.</param>
public sealed record TodayResponse(
    DateTime? DeadlineAt,
    int? WeekId,
    int? DayNumber,
    ChallengeResponse? Challenge,
    IReadOnlyList<MemberTodayResponse> Members);

public sealed record WeekStandingResponse(int UserId, string Username, int Points, int PassedDays, int Rank, bool IsWinner);

public sealed record WeekResultsResponse(int WeekId, WeekStatus Status, IReadOnlyList<WeekStandingResponse> Standings);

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
