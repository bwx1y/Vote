using Microsoft.EntityFrameworkCore;
using Vote.Application.Abstraction.Services;
using Vote.Application.UseCases.Votes.Common;
using Ballot = Vote.Domain.Entities.Vote;
using Vote.Domain.Enums;
using Vote.Infrastructure.Persistence;

namespace Vote.Infrastructure.Services;

public sealed class VotingService(ApplicationDbContext context) : IVotingService
{
    public async Task<VoteStatusResponse> GetStatusAsync(
        Guid electionId,
        Guid voterId,
        CancellationToken cancellationToken)
    {
        var election = await context.Elections.AsNoTracking()
                          .Where(item => item.Id == electionId)
                          .Select(item => new { item.Id, item.Status, item.StartAt, item.EndAt })
                          .SingleOrDefaultAsync(cancellationToken)
                      ?? throw new KeyNotFoundException("Election not found.");

        var registration = await context.ElectionVoters.AsNoTracking()
            .Where(link => link.ElectionId == electionId && link.VoterId == voterId)
            .Select(link => new { link.HasVoted, link.VotedAt })
            .SingleOrDefaultAsync(cancellationToken);

        var now = DateTime.UtcNow;
        var hasVoted = registration?.HasVoted ?? false;
        var canVote = registration is not null &&
                      election.Status == ElectionStatus.Active &&
                      now >= election.StartAt && now <= election.EndAt &&
                      !hasVoted;

        return new VoteStatusResponse(
            election.Id,
            election.Status,
            election.StartAt,
            election.EndAt,
            hasVoted,
            registration?.VotedAt,
            canVote);
    }

    public async Task<VoteReceipt> SubmitAsync(
        Guid electionId,
        Guid voterId,
        Guid candidateId,
        CancellationToken cancellationToken)
    {
        await using var transaction = await context.Database.BeginTransactionAsync(cancellationToken);
        var election = await context.Elections.SingleOrDefaultAsync(item => item.Id == electionId, cancellationToken)
                       ?? throw new KeyNotFoundException("Election not found.");
        var now = DateTime.UtcNow;
        if (election.Status != ElectionStatus.Active || now < election.StartAt || now > election.EndAt)
            throw new ElectionVotingConflictException("Voting is not open for this election.");

        var candidate = await context.Candidates.SingleOrDefaultAsync(
                            item => item.Id == candidateId && item.ElectionId == electionId,
                            cancellationToken)
                        ?? throw new KeyNotFoundException("Candidate not found in this election.");

        var updated = await context.ElectionVoters
            .Where(link => link.ElectionId == electionId && link.VoterId == voterId && !link.HasVoted)
            .ExecuteUpdateAsync(setters => setters
                .SetProperty(link => link.HasVoted, true)
                .SetProperty(link => link.VotedAt, now), cancellationToken);

        if (updated == 0)
        {
            var registration = await context.ElectionVoters.AsNoTracking()
                .Where(link => link.ElectionId == electionId && link.VoterId == voterId)
                .Select(link => new { link.HasVoted })
                .SingleOrDefaultAsync(cancellationToken);

            if (registration is null)
                throw new Vote.Application.Abstraction.Common.Exceptions.ForbiddenAccessException(
                    "Voter is not registered in this election.");

            throw new ElectionVotingConflictException("Voter has already voted.");
        }

        context.Votes.Add(Ballot.Create(candidate, election));
        await context.SaveChangesAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);

        return new VoteReceipt(electionId, now);
    }
}
