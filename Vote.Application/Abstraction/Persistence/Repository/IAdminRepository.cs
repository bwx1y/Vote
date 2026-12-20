using Vote.Domain.Entities;

namespace Vote.Application.Abstraction.Persistence.Repository;

public interface IAdminRepository
{
    Task<Admin> GetByUsername(string username);
    Task<Admin?> FindByIdAsync(Guid id, CancellationToken cancellationToken);
    Task<bool> TryRenameAsync(Admin admin, string username, CancellationToken cancellationToken);
}