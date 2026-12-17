using Pumpalica.Domain.Common;

namespace Pumpalica.Application.Features.Weeks;

public static class WeekErrors
{
    public static readonly Error NotFound =
        Error.NotFound("week.not_found", "Tjedan ne postoji.");

    public static readonly Error AuthorOnly =
        Error.Forbidden("week.author_only", "Ovo može samo autor tjedna.");

    public static readonly Error NotEditable =
        Error.Conflict("week.not_editable", "Tjedan je već krenuo i više se ne može mijenjati.");

    public static readonly Error NotDraft =
        Error.Conflict("week.not_draft", "Objaviti se može samo nacrt.");

    public static readonly Error StartMustBeInFuture =
        Error.Validation("week.start_in_past", "Tjedan može početi najranije sutra.");

    public static readonly Error AlreadyScheduled =
        Error.Conflict("week.already_scheduled", "Grupa već ima zakazan tjedan.");

    public static readonly Error OverlapsActiveWeek =
        Error.Conflict("week.overlaps_active", "Novi tjedan može početi tek nakon završetka aktivnog.");
}
