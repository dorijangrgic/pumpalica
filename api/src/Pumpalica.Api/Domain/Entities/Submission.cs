using Pumpalica.Api.Domain.Enums;

namespace Pumpalica.Api.Domain.Entities;

public class Submission
{
    private Submission()
    {
    }

    /// <summary>A submission waiting for its video.</summary>
    public static Submission Create(int challengeId, int userId, DateTime createdAt) => new()
    {
        ChallengeId = challengeId,
        UserId = userId,
        Status = SubmissionStatus.AwaitingUpload,
        CreatedAt = createdAt
    };

    public int Id { get; set; }
    public int ChallengeId { get; set; }
    public Challenge Challenge { get; set; } = null!;
    public int UserId { get; set; }
    public User User { get; set; } = null!;

    /// <summary>Name of the confirmed video blob.</summary>
    public Guid? VideoId { get; set; }

    /// <summary>Blob name handed out for an upload that is not confirmed yet.</summary>
    public Guid? PendingVideoId { get; set; }

    public SubmissionStatus Status { get; set; }
    public DateTime CreatedAt { get; set; }
    public DateTime? SubmittedAt { get; set; }

    /// <summary>Reps or seconds counted by the on-device AI.</summary>
    public int? AiResult { get; set; }
    public Verdict? AiVerdict { get; set; }
    public string? AiDetails { get; set; }

    public Verdict? FinalVerdict { get; set; }
    public DateTime? FinalizedAt { get; set; }
    public List<Vote> Votes { get; set; } = [];
}
