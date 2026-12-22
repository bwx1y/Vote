using MapsterMapper;
using MediatR;
using Vote.Application.Abstraction.Persistence.Repository;
using Vote.Application.UseCases.Elections.Common;

namespace Vote.Application.UseCases.Elections.Query.GetById;

public sealed record GetElectionByIdQuery(Guid Id) : IRequest<ElectionResponse>;

public sealed class GetElectionByIdHandler(IElectionRepository elections, IMapper mapper)
    : IRequestHandler<GetElectionByIdQuery, ElectionResponse>
{
    public async Task<ElectionResponse> Handle(GetElectionByIdQuery request, CancellationToken cancellationToken)
    {
        var election = await elections.FindByIdAsync(request.Id, cancellationToken)
                       ?? throw new KeyNotFoundException("Election not found.");

        return mapper.Map<ElectionResponse>(election);
    }
}
