using Vote.Domain.Entities;

namespace Vote.Application.Abstraction.Persistence.Repository;

public interface IVoterRepository
{
    Task<Voter> FindByIdentity(string identity);
    Task<Voter?> FindByIdAsync(Guid id, CancellationToken cancellationToken);
}
