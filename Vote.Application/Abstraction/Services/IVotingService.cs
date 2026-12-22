using Vote.Application.UseCases.Votes.Common;

namespace Vote.Application.Abstraction.Services;

public interface IVotingService
{
    Task<VoteStatusResponse> GetStatusAsync(Guid electionId, Guid voterId, CancellationToken cancellationToken);
    Task<VoteReceipt> SubmitAsync(Guid electionId, Guid voterId, Guid candidateId, CancellationToken cancellationToken);
}
