using Vote.Application.UseCases.Votes.Common;

namespace Vote.Application.Abstraction.Services;

public interface IElectionResultsService
{
    Task<ElectionResultsResponse> GetAsync(
        Guid electionId,
        Guid? adminId,
        bool isSuperAdmin,
        Guid? voterId,
        CancellationToken cancellationToken);
}
