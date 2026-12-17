using Pumpalica.Api.Domain.Enums;

namespace Pumpalica.Api.Features.Weeks.Save;

public sealed record ChallengeInput(int DayIndex, ExerciseType ExerciseType, int Target, string? Title, ExerciseUnit? Unit);
