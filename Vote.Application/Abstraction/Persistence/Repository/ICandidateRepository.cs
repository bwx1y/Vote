using Vote.Domain.Entities;

namespace Vote.Application.Abstraction.Persistence.Repository;

public interface ICandidateRepository
{
    Task<(ICollection<Candidate> Items, bool HasNextPage)> FindAllByElectionAsync(
        Guid electionId,
        int page,
        int limit,
        string? search = null,
        CancellationToken cancellationToken = default);

    Task<Candidate?> FindByIdAsync(Guid electionId, Guid id, CancellationToken cancellationToken);
    Task<bool> TryAddAsync(Candidate candidate, CancellationToken cancellationToken);
    Task<bool> TryUpdateAsync(Candidate candidate, CancellationToken cancellationToken);
    Task DeleteAsync(Candidate candidate, CancellationToken cancellationToken);
}
