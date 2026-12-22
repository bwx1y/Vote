using Vote.Application.UseCases.Voters.Common;
using Vote.Domain.Entities;

namespace Vote.Application.Abstraction.Persistence.Repository;

public interface IVoterRepository
{
    Task<Voter> FindByIdentity(string identity);
    Task<Voter?> FindByIdAsync(Guid id, CancellationToken cancellationToken);
    Task<(ICollection<VoterResponse> Items, bool HasNextPage)> FindAllAsync(
        int page,
        int limit,
        Guid? electionId,
        bool? hasVoted,
        string? search,
        string? groupLabel,
        Guid? assignedAdminId,
        CancellationToken cancellationToken);
}
