using Pumpalica.Api.Domain.Common;

namespace Pumpalica.Api.Features.Submissions;

public static class SubmissionErrors
{
    public static readonly Error ChallengeNotFound =
        Error.NotFound("challenge.not_found", "Izazov ne postoji.");

    public static readonly Error NotFound =
        Error.NotFound("submission.not_found", "Predaja ne postoji.");

    public static readonly Error EmailNotConfirmed =
        Error.Forbidden("submission.email_not_confirmed", "Potvrdi e-mail prije predaje videa.");

    public static readonly Error WeekNotActive =
        Error.Conflict("submission.week_not_active", "Tjedan nije aktivan.");

    public static readonly Error NotToday =
        Error.Conflict("submission.not_today", "Video se može predati samo na dan izazova.");

    public static readonly Error UnknownUpload =
        Error.Validation("submission.unknown_upload", "Ovaj video nije najavljen za predaju. Zatraži novi link za upload.");

    public static readonly Error VideoMissing =
        Error.Validation("submission.video_missing", "Video nije stigao ili je prazan. Pošalji ga ponovo.");

    public static readonly Error NoVideo =
        Error.NotFound("submission.no_video", "Za ovu predaju još nema videa.");

    public static readonly Error CannotVoteOwn =
        Error.Forbidden("vote.own_submission", "Ne možeš glasati za svoj video.");

    public static readonly Error VotingClosed =
        Error.Conflict("vote.closed", "Glasanje za ovaj video je završeno.");
}
