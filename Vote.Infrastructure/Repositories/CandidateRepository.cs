using Microsoft.EntityFrameworkCore;
using MySqlConnector;
using Vote.Application.Abstraction.Persistence.Repository;
using Vote.Domain.Entities;
using Vote.Infrastructure.Persistence;

namespace Vote.Infrastructure.Repositories;

public class CandidateRepository(ApplicationDbContext context) : ICandidateRepository
{
    public async Task<(ICollection<Candidate> Items, int TotalCount)> FindAllByElectionAsync(
        Guid electionId,
        int page,
        int limit,
        string? search = null,
        CancellationToken cancellationToken = default)
    {
        page = Math.Max(1, page);
        var size = Math.Clamp(limit, 1, 100);

        var query = context.Candidates
            .AsNoTracking()
            .Where(c => c.ElectionId == electionId);

        if (!string.IsNullOrWhiteSpace(search))
            query = query.Where(c => c.Name.Contains(search));

        var totalCount = await query.CountAsync(cancellationToken);
        var skip = (int)Math.Min((long)(page - 1) * size, int.MaxValue);
        var items = await query
            .OrderBy(c => c.OrderNumber)
            .ThenBy(c => c.CreatedAt)
            .ThenBy(c => c.Id)
            .Skip(skip)
            .Take(size)
            .ToListAsync(cancellationToken);

        return (items, totalCount);
    }

    public Task<Candidate?> FindByIdAsync(Guid electionId, Guid id, CancellationToken cancellationToken) =>
        context.Candidates.SingleOrDefaultAsync(
            c => c.ElectionId == electionId && c.Id == id,
            cancellationToken);

    public async Task<bool> TryAddAsync(Candidate candidate, CancellationToken cancellationToken)
    {
        context.Candidates.Add(candidate);
        return await TrySaveAsync(cancellationToken);
    }

    public Task<bool> TryUpdateAsync(Candidate candidate, CancellationToken cancellationToken) =>
        TrySaveAsync(cancellationToken);

    public async Task DeleteAsync(Candidate candidate, CancellationToken cancellationToken)
    {
        context.Candidates.Remove(candidate);
        await context.SaveChangesAsync(cancellationToken);
    }

    private async Task<bool> TrySaveAsync(CancellationToken cancellationToken)
    {
        try
        {
            await context.SaveChangesAsync(cancellationToken);
            return true;
        }
        catch (DbUpdateException ex) when (ex.InnerException is MySqlException { ErrorCode: MySqlErrorCode.DuplicateKeyEntry })
        {
            return false;
        }
    }
}
