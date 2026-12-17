using Pumpalica.Api.Domain.Entities;

namespace Pumpalica.Api.Features.Submissions;

public interface ISubmissionRepository
{
    /// <summary>Challenge with its week and the week's group.</summary>
    Task<Challenge?> GetChallengeReadOnlyAsync(int challengeId, CancellationToken cancellationToken = default);

    /// <summary>Submission with user, votes, and challenge → week → group.</summary>
    Task<Submission?> GetWithDetailsAsync(int submissionId, CancellationToken cancellationToken = default);

    /// <inheritdoc cref="GetWithDetailsAsync"/>
    Task<Submission?> GetWithDetailsReadOnlyAsync(int submissionId, CancellationToken cancellationToken = default);

    Task<Submission?> GetForUserAsync(int challengeId, int userId, CancellationToken cancellationToken = default);

    /// <summary>Submitted, not yet finalized submissions of the group that the user did not make and did not vote on.</summary>
    Task<List<Submission>> GetToReviewReadOnlyAsync(int groupId, int userId, CancellationToken cancellationToken = default);

    Task<bool> IsEmailConfirmedAsync(int userId, CancellationToken cancellationToken = default);

    void Add(Submission submission);

    void RemoveVotes(IEnumerable<Vote> votes);
}
