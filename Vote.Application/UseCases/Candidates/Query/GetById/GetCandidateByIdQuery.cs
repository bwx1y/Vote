using MapsterMapper;
using MediatR;
using Vote.Application.Abstraction.Persistence.Repository;
using Vote.Application.UseCases.Candidates.Common;

namespace Vote.Application.UseCases.Candidates.Query.GetById;

public sealed record GetCandidateByIdQuery(Guid ElectionId, Guid Id) : IRequest<CandidateResponse>;

public sealed class GetCandidateByIdHandler(
    IElectionRepository elections,
    ICandidateRepository candidates,
    IMapper mapper) : IRequestHandler<GetCandidateByIdQuery, CandidateResponse>
{
    public async Task<CandidateResponse> Handle(
        GetCandidateByIdQuery request,
        CancellationToken cancellationToken)
    {
        await elections.FindById(request.ElectionId);

        var candidate = await candidates.FindByIdAsync(request.ElectionId, request.Id, cancellationToken)
                        ?? throw new KeyNotFoundException("Candidate not found.");

        return mapper.Map<CandidateResponse>(candidate);
    }
}
