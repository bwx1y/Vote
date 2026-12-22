using Microsoft.EntityFrameworkCore;
using MySqlConnector;
using Vote.Application.Abstraction.Persistence.Repository;
using Vote.Domain.Entities;
using Vote.Infrastructure.Persistence;

namespace Vote.Infrastructure.Repositories;

public class ElectionAdminRepository(ApplicationDbContext context) : IElectionAdminRepository
{
    public async Task<ICollection<ElectionAdmin>> FindByElectionIdAsync(
        Guid electionId,
        CancellationToken cancellationToken)
    {
        return await context.ElectionAdmins
            .AsNoTracking()
            .Include(e => e.Admin)
            .Where(e => e.ElectionId == electionId)
            .OrderBy(e => e.AssignedAt)
            .ThenBy(e => e.AdminId)
            .ToListAsync(cancellationToken);
    }

    public Task<ElectionAdmin?> FindAsync(Guid electionId, Guid adminId, CancellationToken cancellationToken) =>
        context.ElectionAdmins.SingleOrDefaultAsync(
            e => e.ElectionId == electionId && e.AdminId == adminId,
            cancellationToken);

    public async Task<bool> TryAddAsync(ElectionAdmin electionAdmin, CancellationToken cancellationToken)
    {
        context.ElectionAdmins.Add(electionAdmin);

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

    public async Task DeleteAsync(ElectionAdmin electionAdmin, CancellationToken cancellationToken)
    {
        context.ElectionAdmins.Remove(electionAdmin);
        await context.SaveChangesAsync(cancellationToken);
    }
}
