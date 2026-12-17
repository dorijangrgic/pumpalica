using Pumpalica.Api.Domain.Enums;

namespace Pumpalica.Api.Domain.Rules;

public static class ExerciseCatalog
{
    public sealed record ExerciseInfo(ExerciseType Type, string Name, ExerciseUnit Unit, bool SupportsAi);

    private static readonly Dictionary<ExerciseType, ExerciseInfo> Exercises = new()
    {
        [ExerciseType.PushUp] = new(ExerciseType.PushUp, "Sklekovi", ExerciseUnit.Reps, true),
        [ExerciseType.Squat] = new(ExerciseType.Squat, "Čučnjevi", ExerciseUnit.Reps, true),
        [ExerciseType.Lunge] = new(ExerciseType.Lunge, "Iskoraci", ExerciseUnit.Reps, true),
        [ExerciseType.Crunch] = new(ExerciseType.Crunch, "Trbušnjaci", ExerciseUnit.Reps, true),
        [ExerciseType.JumpingJack] = new(ExerciseType.JumpingJack, "Pajaci", ExerciseUnit.Reps, true),
        [ExerciseType.Burpee] = new(ExerciseType.Burpee, "Burpees", ExerciseUnit.Reps, true),
        [ExerciseType.Plank] = new(ExerciseType.Plank, "Plank", ExerciseUnit.Seconds, true),
        [ExerciseType.Custom] = new(ExerciseType.Custom, "Vlastita vježba", ExerciseUnit.Reps, false),
    };

    public static IReadOnlyCollection<ExerciseInfo> All => Exercises.Values;

    public static ExerciseInfo Get(ExerciseType type) => Exercises[type];
}
