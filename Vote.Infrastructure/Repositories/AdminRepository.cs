using Microsoft.EntityFrameworkCore;
using MySqlConnector;
using Vote.Application.Abstraction.Persistence.Repository;
using Vote.Domain.Entities;
using Vote.Infrastructure.Persistence;

namespace Vote.Infrastructure.Repositories;

public class AdminRepository(ApplicationDbContext context): IAdminRepository
{
    public async Task<Admin> GetByUsername(string username)
    {
        var entity = await context.Admins.FirstOrDefaultAsync(x => x.Username == username);
        if (entity is null) throw new KeyNotFoundException("User not found");
        return entity;
    }

    public Task<Admin?> FindByIdAsync(Guid id, CancellationToken cancellationToken) =>
        context.Admins.SingleOrDefaultAsync(admin => admin.Id == id, cancellationToken);

    public async Task<bool> TryRenameAsync(Admin admin, string username, CancellationToken cancellationToken)
    {
        admin.Rename(username);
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