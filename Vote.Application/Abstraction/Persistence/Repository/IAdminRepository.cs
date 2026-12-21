using Vote.Domain.Entities;
using Vote.Domain.Enums;

namespace Vote.Application.Abstraction.Persistence.Repository;

public interface IAdminRepository
{
    Task<(ICollection<Admin> Items, bool HasNextPage)> FindAll(
        int page,
        string? search = null,
        AdminRole? role = null,
        int limit = 10,
        CancellationToken cancellationToken = default);

    Task<Admin> FindByUsername(string username);
    Task<Admin?> FindByIdAsync(Guid id, CancellationToken cancellationToken);
    Task<bool> TryRenameAsync(Admin admin, string username, CancellationToken cancellationToken);
    Task<bool> TryAddAsync(Admin admin, CancellationToken cancellationToken);
    Task<bool> TryUpdateAsync(Admin admin, CancellationToken cancellationToken);
    Task DeleteAsync(Admin admin, CancellationToken cancellationToken);
}
