using Pumpalica.Api.Common.Abstractions;

namespace Pumpalica.Api.Common;

/// <summary>Texts of every push notification, in one place.</summary>
public static class Notifications
{
    public static PushMessage MemberJoined(int groupId, string username) =>
        new("Novi član", $"{username} je sada u grupi.", Url("grupa", groupId), $"group-{groupId}-joined");

    public static PushMessage AddedToGroup(int groupId, string groupName, string addedBy) =>
        new("Nova grupa", $"{addedBy} te dodao/la u grupu {groupName}.", Url("grupa", groupId), $"group-{groupId}-added");

    public static PushMessage GroupDeleted(int groupId, string groupName, string deletedBy) =>
        new("Grupa obrisana", $"{deletedBy} je obrisao/la grupu {groupName}.", "/danas", $"group-{groupId}-deleted");

    public static PushMessage WeekScheduled(int groupId, int weekId, string author, DateOnly start) =>
        new("Novi tjedan", $"Plan za tjedan od {start:d.M.} je objavljen (autor: {author}). Pogledaj ga.", Url("danas", groupId), $"week-{weekId}");

    public static PushMessage WeekStarted(int groupId, int weekId, string todayTitle, int target, string unit) =>
        new("Krenulo je!", $"Danas: {target} {unit} – {todayTitle} 💪", Url("danas", groupId), $"week-{weekId}");

    public static PushMessage DailyReminder(int groupId, int dayNumber, string title, int target, string unit) =>
        new($"Dan {dayNumber}/7", $"{title}: {target} {unit}. Snimi se!", Url("danas", groupId), $"reminder-{groupId}");

    public static PushMessage EveningReminder(int groupId, string title) =>
        new("Još stigneš", $"Današnji izazov ({title}) još nije odrađen.", Url("danas", groupId), $"reminder-{groupId}");

    public static PushMessage Submitted(int groupId, string username, string title, int target, string unit) =>
        new("Novi video", $"{username}: {title}, {target} {unit} odrađeno. Ocijeni video!", Url("ocijeni", groupId), $"review-{groupId}");

    public static PushMessage SubmissionFinalized(int groupId, int submissionId, string title, bool passed, int points) =>
        passed
            ? new("Prošao si ✅", $"{title}: +{points} bodova", Url("poredak", groupId), $"submission-{submissionId}")
            : new("Nije prošlo ❌", $"{title} ovaj put nije priznat.", Url("danas", groupId), $"submission-{submissionId}");

    public static PushMessage WeekFinished(int groupId, int weekId, IReadOnlyCollection<string> winners) =>
        new("Tjedan je završio 🏆",
            winners.Count == 0 ? "Pogledaj rezultate." : $"Pobjednik tjedna: {string.Join(", ", winners)}. Pogledaj rezultate.",
            Url($"tjedan/{weekId}/rezultati", groupId),
            $"week-{weekId}");

    public static PushMessage Test() =>
        new("Pumpalica 🔔", "Obavijesti rade na ovom uređaju.", "/profil", "test");

    /// <summary>
    /// Link to a screen of the PWA (Croatian routes); <c>grupa</c> makes the app switch to that group first.
    /// </summary>
    private static string Url(string path, int groupId) => $"/{path}?grupa={groupId}";

    public static string UnitLabel(Domain.Enums.ExerciseUnit unit) =>
        unit == Domain.Enums.ExerciseUnit.Seconds ? "s" : "ponavljanja";
}
