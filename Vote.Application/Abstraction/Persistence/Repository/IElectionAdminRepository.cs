using Vote.Domain.Entities;

namespace Vote.Application.Abstraction.Persistence.Repository;

public interface IElectionAdminRepository
{
    Task<ICollection<ElectionAdmin>> FindByElectionIdAsync(Guid electionId, CancellationToken cancellationToken);
    Task<ElectionAdmin?> FindAsync(Guid electionId, Guid adminId, CancellationToken cancellationToken);
    Task<bool> TryAddAsync(ElectionAdmin electionAdmin, CancellationToken cancellationToken);
    Task DeleteAsync(ElectionAdmin electionAdmin, CancellationToken cancellationToken);
}
