namespace Pumpalica.Api.Domain.Entities;

public class Vote
{
    private Vote()
    {
    }

    public static Vote Create(int submissionId, int voterId, bool isPass, DateTime createdAt) => new()
    {
        SubmissionId = submissionId,
        VoterId = voterId,
        IsPass = isPass,
        CreatedAt = createdAt,
        UpdatedAt = createdAt
    };

    public int SubmissionId { get; set; }
    public Submission Submission { get; set; } = null!;
    public int VoterId { get; set; }
    public User Voter { get; set; } = null!;
    public bool IsPass { get; set; }
    public DateTime CreatedAt { get; set; }
    public DateTime UpdatedAt { get; set; }
}
