using Microsoft.EntityFrameworkCore;
using MySqlConnector;
using Vote.Application.Abstraction.Persistence.Repository;
using Vote.Domain.Entities;
using Vote.Domain.Enums;
using Vote.Infrastructure.Persistence;

namespace Vote.Infrastructure.Repositories;

public class ElectionRepository(ApplicationDbContext context) : IElectionRepository
{
    public async Task<(ICollection<Election> Items, int TotalCount)> FindAllAsync(
        int page,
        int limit,
        ElectionStatus? status = null,
        string? search = null,
        CancellationToken cancellationToken = default)
    {
        page = Math.Max(1, page);
        var size = Math.Clamp(limit, 1, 100);

        var query = context.Elections.AsNoTracking();

        if (status.HasValue)
            query = query.Where(e => e.Status == status.Value);

        if (!string.IsNullOrWhiteSpace(search))
        {
            var term = search.Trim();
            query = query.Where(e => e.Title.Contains(term) || e.Slug.Contains(term));
        }

        var totalCount = await query.CountAsync(cancellationToken);
        var skip = (int)Math.Min((long)(page - 1) * size, int.MaxValue);
        var items = await query
            .OrderByDescending(e => e.CreatedAt)
            .ThenBy(e => e.Id)
            .Skip(skip)
            .Take(size)
            .ToListAsync(cancellationToken);

        return (items, totalCount);
    }

    public async Task<Election> FindById(Guid id)
    {
        var entity = await context.Elections.FindAsync(id);
        if (entity is null) throw new KeyNotFoundException("Election not found");

        return entity;
    }

    public Task<Election?> FindByIdAsync(Guid id, CancellationToken cancellationToken) =>
        context.Elections.SingleOrDefaultAsync(election => election.Id == id, cancellationToken);

    public Task<Election?> FindBySlug(string slug)
    {
        return context.Elections.AsNoTracking().FirstOrDefaultAsync(election => election.Slug == slug);
    }

    public async Task<bool> TryAddAsync(Election election, CancellationToken cancellationToken)
    {
        context.Elections.Add(election);
        return await TrySaveAsync(cancellationToken);
    }

    public Task<bool> TryUpdateAsync(Election election, CancellationToken cancellationToken) =>
        TrySaveAsync(cancellationToken);

    public async Task DeleteAsync(Election election, CancellationToken cancellationToken)
    {
        context.Elections.Remove(election);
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
