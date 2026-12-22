using Microsoft.EntityFrameworkCore;
using Vote.Application.Abstraction.Services;
using Vote.Application.UseCases.Votes.Common;
using Vote.Domain.Enums;
using Vote.Infrastructure.Persistence;

namespace Vote.Infrastructure.Services;

public sealed class ElectionResultsService(
    ApplicationDbContext context,
    IElectionAccessService electionAccess) : IElectionResultsService
{
    public async Task<ElectionResultsResponse> GetAsync(
        Guid electionId,
        Guid? adminId,
        bool isSuperAdmin,
        Guid? voterId,
        CancellationToken cancellationToken)
    {
        var election = await context.Elections.AsNoTracking()
                          .SingleOrDefaultAsync(item => item.Id == electionId, cancellationToken)
                      ?? throw new KeyNotFoundException("Election not found.");

        if (adminId.HasValue)
        {
            await electionAccess.EnsureCanManageAsync(electionId, adminId.Value, isSuperAdmin, cancellationToken);
        }
        else if (voterId.HasValue)
        {
            if (election.Status is not (ElectionStatus.Active or ElectionStatus.Closed))
                throw new Vote.Application.Abstraction.Common.Exceptions.ForbiddenAccessException(
                    "Voters cannot view results for a draft election.");

            var isRegistered = await context.ElectionVoters.AsNoTracking()
                .AnyAsync(link => link.ElectionId == electionId && link.VoterId == voterId.Value, cancellationToken);
            if (!isRegistered)
                throw new Vote.Application.Abstraction.Common.Exceptions.ForbiddenAccessException(
                    "Voter is not registered in this election.");
        }
        else
        {
            throw new UnauthorizedAccessException("Invalid account identity.");
        }

        var totalRegistered = await context.ElectionVoters.AsNoTracking()
            .CountAsync(link => link.ElectionId == electionId, cancellationToken);
        var totalVotes = await context.Votes.IgnoreQueryFilters().AsNoTracking()
            .CountAsync(vote => vote.ElectionId == electionId, cancellationToken);
        var candidates = await context.Candidates.AsNoTracking()
            .Where(candidate => candidate.ElectionId == electionId)
            .OrderBy(candidate => candidate.OrderNumber)
            .ThenBy(candidate => candidate.Id)
            .Select(candidate => new
            {
                candidate.Id,
                candidate.OrderNumber,
                candidate.Name,
                candidate.PictureUrl,
                Votes = context.Votes.IgnoreQueryFilters().AsNoTracking().Count(vote =>
                    vote.ElectionId == electionId && vote.CandidateId == candidate.Id)
            })
            .ToListAsync(cancellationToken);

        return new ElectionResultsResponse(
            election.Id,
            election.Title,
            election.Status,
            election.StartAt,
            election.EndAt,
            totalRegistered,
            totalVotes,
            totalRegistered == 0 ? 0 : Math.Round((decimal)totalVotes * 100 / totalRegistered, 2),
            candidates.Select(candidate => new ElectionCandidateResult(
                candidate.Id,
                candidate.OrderNumber,
                candidate.Name,
                candidate.PictureUrl,
                candidate.Votes,
                totalVotes == 0 ? 0 : Math.Round((decimal)candidate.Votes * 100 / totalVotes, 2)))
                .ToArray());
    }
}
