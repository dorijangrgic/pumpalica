using Microsoft.EntityFrameworkCore;
using Pumpalica.Api.Domain.Common;
using Pumpalica.Api.Domain.Entities;
using Pumpalica.Api.Domain.Enums;
using Pumpalica.Api.Infrastructure.Persistence;

namespace Pumpalica.Api.Features.Submissions;

internal sealed class SubmissionRepository(PumpalicaDbContext db) : ISubmissionRepository
{
    public async Task<Result<Challenge>> GetChallengeAsync(int challengeId, CancellationToken cancellationToken = default) =>
        await db.Set<Challenge>()
            .Include(c => c.Week).ThenInclude(w => w.Group)
            .SingleOrDefaultAsync(c => c.Id == challengeId, cancellationToken) is { } challenge
            ? challenge
            : SubmissionErrors.ChallengeNotFound;

    public async Task<Result<Submission>> GetAsync(int submissionId, CancellationToken cancellationToken = default) =>
        await WithDetails().AsTracking().SingleOrDefaultAsync(s => s.Id == submissionId, cancellationToken) is { } submission
            ? submission
            : SubmissionErrors.NotFound;

    public Task<Submission?> GetForUserAsync(int challengeId, int userId, CancellationToken cancellationToken = default) =>
        db.Set<Submission>().AsTracking().SingleOrDefaultAsync(s => s.ChallengeId == challengeId && s.UserId == userId, cancellationToken);

    public async Task<IReadOnlyList<Submission>> GetToReviewAsync(int groupId, int userId, CancellationToken cancellationToken = default) =>
        await WithDetails()
            .Where(s => s.Challenge.Week.GroupId == groupId
                && s.Status == SubmissionStatus.Submitted
                && s.UserId != userId
                && !s.Votes.Any(v => v.VoterId == userId))
            .ToListAsync(cancellationToken);

    public Task<bool> IsEmailConfirmedAsync(int userId, CancellationToken cancellationToken = default) =>
        db.Set<User>().AnyAsync(u => u.Id == userId && u.EmailConfirmed, cancellationToken);

    public void Add(Submission submission) => db.Set<Submission>().Add(submission);

    public void RemoveVotes(IEnumerable<Vote> votes) => db.Set<Vote>().RemoveRange(votes);

    private IQueryable<Submission> WithDetails() =>
        db.Set<Submission>()
            .Include(s => s.User)
            .Include(s => s.Votes)
            .Include(s => s.Challenge).ThenInclude(c => c.Week).ThenInclude(w => w.Group);
}
