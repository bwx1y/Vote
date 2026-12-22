using Microsoft.EntityFrameworkCore;
using MySqlConnector;
using Vote.Application.Abstraction.Persistence.Repository;
using Vote.Domain.Entities;
using Vote.Domain.Enums;
using Vote.Infrastructure.Persistence;

namespace Vote.Infrastructure.Repositories;

public class AdminRepository(ApplicationDbContext context): IAdminRepository
{
    public async Task<(ICollection<Admin> Items, int TotalCount)> FindAll(
        int page,
        string? search = null,
        AdminRole? role = null,
        int limit = 10,
        CancellationToken cancellationToken = default)
    {
        page = Math.Max(1, page);
        var size = Math.Clamp(limit, 1, 100);

        var query = context.Admins.AsNoTracking();
        if (!string.IsNullOrWhiteSpace(search)) query = query.Where(admin => admin.Username.Contains(search));
        if (role != null) query = query.Where(admin => admin.Role == role);

        var totalCount = await query.CountAsync(cancellationToken);
        var skip = (int)Math.Min((long)(page - 1) * size, int.MaxValue);
        var items = await query.OrderBy(admin => admin.CreatedAt)
            .ThenBy(admin => admin.Id)
            .Skip(skip)
            .Take(size)
            .ToListAsync(cancellationToken);

        return (items, totalCount);
    }

    public async Task<Admin> FindByUsername(string username)
    {
        var entity = await context.Admins.FirstOrDefaultAsync(x => x.Username == username);
        if (entity is null) throw new KeyNotFoundException("User not found");
        return entity;
    }

    public Task<Admin?> FindByIdAsync(Guid id, CancellationToken cancellationToken) =>
        context.Admins.SingleOrDefaultAsync(admin => admin.Id == id, cancellationToken);

    public Task<bool> TryRenameAsync(Admin admin, string username, CancellationToken cancellationToken)
    {
        admin.Rename(username);
        return TryUpdateAsync(admin, cancellationToken);
    }

    public async Task<bool> TryAddAsync(Admin admin, CancellationToken cancellationToken)
    {
        context.Admins.Add(admin);
        return await TrySaveAsync(cancellationToken);
    }

    public Task<bool> TryUpdateAsync(Admin admin, CancellationToken cancellationToken) =>
        TrySaveAsync(cancellationToken);

    public async Task DeleteAsync(Admin admin, CancellationToken cancellationToken)
    {
        context.Admins.Remove(admin);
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
