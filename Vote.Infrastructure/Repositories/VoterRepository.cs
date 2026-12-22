using Microsoft.EntityFrameworkCore;
using Vote.Application.Abstraction.Persistence.Repository;
using Vote.Application.UseCases.Voters.Common;
using Vote.Domain.Entities;
using Vote.Infrastructure.Persistence;

namespace Vote.Infrastructure.Repositories;

public class VoterRepository(ApplicationDbContext context) : IVoterRepository
{
    public async Task<Voter> FindByIdentity(string identity)
    {
        var entity = await context.Voters.FirstOrDefaultAsync(f => f.Identifier == identity);
        if (entity == null) throw new KeyNotFoundException("Voter not found");
        return entity;
    }

    public Task<Voter?> FindByIdAsync(Guid id, CancellationToken cancellationToken) =>
        context.Voters.SingleOrDefaultAsync(voter => voter.Id == id, cancellationToken);

    public async Task<(ICollection<VoterResponse> Items, bool HasNextPage)> FindAllAsync(
        int page,
        int limit,
        Guid? electionId,
        bool? hasVoted,
        string? search,
        string? groupLabel,
        Guid? assignedAdminId,
        CancellationToken cancellationToken)
    {
        page = Math.Max(1, page);
        var size = Math.Clamp(limit, 1, 100);
        var trimmedSearch = search?.Trim();
        var trimmedGroup = groupLabel?.Trim();

        if (electionId.HasValue)
        {
            var query = context.ElectionVoters
                .AsNoTracking()
                .Where(ev => ev.ElectionId == electionId.Value);

            if (hasVoted.HasValue)
                query = query.Where(ev => ev.HasVoted == hasVoted.Value);

            if (!string.IsNullOrWhiteSpace(trimmedSearch))
                query = query.Where(ev => ev.Voter.Identifier.Contains(trimmedSearch) || ev.Voter.FullName.Contains(trimmedSearch));

            if (!string.IsNullOrWhiteSpace(trimmedGroup))
                query = query.Where(ev => ev.Voter.GroupLabel == trimmedGroup);

            var items = await query
                .OrderBy(ev => ev.Voter.FullName)
                .ThenBy(ev => ev.VoterId)
                .Skip((page - 1) * size)
                .Take(size + 1)
                .Select(ev => new VoterResponse(
                    ev.Voter.Id,
                    ev.Voter.Identifier,
                    ev.Voter.FullName,
                    ev.Voter.GroupLabel,
                    ev.HasVoted,
                    ev.VotedAt,
                    ev.Voter.CreatedAt))
                .ToListAsync(cancellationToken);

            var hasNextPage = items.Count > size;
            if (hasNextPage) items.RemoveAt(size);

            return (items, hasNextPage);
        }

        var voterQuery = context.Voters.AsNoTracking();

        if (assignedAdminId.HasValue)
        {
            var assignedElectionIds = await context.ElectionAdmins
                .AsNoTracking()
                .Where(ea => ea.AdminId == assignedAdminId.Value)
                .Select(ea => ea.ElectionId)
                .ToListAsync(cancellationToken);

            if (assignedElectionIds.Count == 0)
                return (Array.Empty<VoterResponse>(), false);

            voterQuery = voterQuery.Where(v =>
                context.ElectionVoters.Any(ev => ev.VoterId == v.Id && assignedElectionIds.Contains(ev.ElectionId)));
        }

        if (!string.IsNullOrWhiteSpace(trimmedSearch))
            voterQuery = voterQuery.Where(v => v.Identifier.Contains(trimmedSearch) || v.FullName.Contains(trimmedSearch));

        if (!string.IsNullOrWhiteSpace(trimmedGroup))
            voterQuery = voterQuery.Where(v => v.GroupLabel == trimmedGroup);

        var voterItems = await voterQuery
            .OrderBy(v => v.FullName)
            .ThenBy(v => v.Id)
            .Skip((page - 1) * size)
            .Take(size + 1)
            .Select(v => new VoterResponse(
                v.Id,
                v.Identifier,
                v.FullName,
                v.GroupLabel,
                null,
                null,
                v.CreatedAt))
            .ToListAsync(cancellationToken);

        var voterHasNextPage = voterItems.Count > size;
        if (voterHasNextPage) voterItems.RemoveAt(size);

        return (voterItems, voterHasNextPage);
    }
}
