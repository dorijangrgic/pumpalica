using Pumpalica.Application.Abstractions;

namespace Pumpalica.Application.Common;

/// <summary>Texts of every push notification, in one place.</summary>
public static class Notifications
{
    public static PushMessage MemberJoined(int groupId, string nickname) =>
        new("Novi član", $"{nickname} je sada u grupi.", $"/grupe/{groupId}", $"group-{groupId}-joined");

    public static PushMessage WeekScheduled(int groupId, int weekId, string author, DateOnly start) =>
        new("Novi tjedan", $"Plan za tjedan od {start:d.M.} je objavljen (autor: {author}). Pogledaj ga.", $"/tjedni/{weekId}", $"week-{weekId}");

    public static PushMessage WeekStarted(int weekId, string todayTitle, int target, string unit) =>
        new("Krenulo je!", $"Danas: {target} {unit} – {todayTitle} 💪", $"/tjedni/{weekId}", $"week-{weekId}");

    public static PushMessage DailyReminder(int groupId, int dayNumber, string title, int target, string unit) =>
        new($"Dan {dayNumber}/7", $"{title}: {target} {unit}. Snimi se!", $"/grupe/{groupId}/danas", $"reminder-{groupId}");

    public static PushMessage EveningReminder(int groupId, string title) =>
        new("Još stigneš", $"Današnji izazov ({title}) još nije odrađen.", $"/grupe/{groupId}/danas", $"reminder-{groupId}");

    public static PushMessage Submitted(int groupId, string nickname, string title, int target, string unit) =>
        new("Novi video", $"{nickname}: {title}, {target} {unit} odrađeno. Ocijeni video!", $"/grupe/{groupId}/ocijeni", $"review-{groupId}");

    public static PushMessage SubmissionFinalized(int submissionId, string title, bool passed, int points) =>
        passed
            ? new("Prošao si ✅", $"{title}: +{points} bodova", $"/predaje/{submissionId}")
            : new("Nije prošlo ❌", $"{title} ovaj put nije priznat.", $"/predaje/{submissionId}");

    public static PushMessage WeekFinished(int weekId, IReadOnlyCollection<string> winners) =>
        new("Tjedan je završio 🏆",
            winners.Count == 0 ? "Pogledaj rezultate." : $"Pobjednik tjedna: {string.Join(", ", winners)}. Pogledaj rezultate.",
            $"/tjedni/{weekId}/rezultati",
            $"week-{weekId}");

    public static string UnitLabel(Domain.Enums.ExerciseUnit unit) =>
        unit == Domain.Enums.ExerciseUnit.Seconds ? "s" : "ponavljanja";
}
