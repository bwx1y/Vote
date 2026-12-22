using Vote.Domain.Entities;
using Vote.Domain.Enums;

namespace Vote.Application.Abstraction.Persistence.Repository;

public interface IElectionRepository
{
    Task<(ICollection<Election> Items, bool HasNextPage)> FindAllAsync(
        int page,
        int limit,
        ElectionStatus? status = null,
        string? search = null,
        CancellationToken cancellationToken = default);

    Task<Election> FindById(Guid id);
    Task<Election?> FindByIdAsync(Guid id, CancellationToken cancellationToken);
    Task<Election?> FindBySlug(string slug);
    Task<bool> TryAddAsync(Election election, CancellationToken cancellationToken);
    Task<bool> TryUpdateAsync(Election election, CancellationToken cancellationToken);
    Task DeleteAsync(Election election, CancellationToken cancellationToken);
}
