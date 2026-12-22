using MapsterMapper;
using MediatR;
using Vote.Application.Abstraction.Persistence.Repository;
using Vote.Application.UseCases.ElectionAdmins.Common;

namespace Vote.Application.UseCases.ElectionAdmins.Query.Get;

public sealed record GetElectionAdminsQuery(Guid ElectionId) : IRequest<ICollection<ElectionAdminResponse>>;

public sealed class GetElectionAdminsHandler(
    IElectionRepository elections,
    IElectionAdminRepository electionAdmins,
    IMapper mapper) : IRequestHandler<GetElectionAdminsQuery, ICollection<ElectionAdminResponse>>
{
    public async Task<ICollection<ElectionAdminResponse>> Handle(
        GetElectionAdminsQuery request,
        CancellationToken cancellationToken)
    {
        await elections.FindById(request.ElectionId);

        var items = await electionAdmins.FindByElectionIdAsync(request.ElectionId, cancellationToken);
        return mapper.Map<ICollection<ElectionAdminResponse>>(items);
    }
}
