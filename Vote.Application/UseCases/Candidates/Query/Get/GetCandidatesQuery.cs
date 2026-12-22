using MapsterMapper;
using MediatR;
using Vote.Application.Abstraction.Persistence.Repository;
using Vote.Application.UseCases.Candidates.Common;

namespace Vote.Application.UseCases.Candidates.Query.Get;

public sealed record GetCandidatesQuery(Guid ElectionId, int Page, int Limit, string? Search)
    : IRequest<(ICollection<CandidateResponse> Items, bool HasNextPage, int Page, int PageSize)>;

public sealed class GetCandidatesHandler(
    IElectionRepository elections,
    ICandidateRepository candidates,
    IMapper mapper)
    : IRequestHandler<GetCandidatesQuery, (ICollection<CandidateResponse> Items, bool HasNextPage, int Page, int PageSize)>
{
    public async Task<(ICollection<CandidateResponse> Items, bool HasNextPage, int Page, int PageSize)> Handle(
        GetCandidatesQuery request,
        CancellationToken cancellationToken)
    {
        await elections.FindById(request.ElectionId);

        var page = Math.Max(1, request.Page);
        var size = Math.Clamp(request.Limit, 1, 100);

        var result = await candidates.FindAllByElectionAsync(
            request.ElectionId,
            page,
            size,
            request.Search,
            cancellationToken);

        return (mapper.Map<ICollection<CandidateResponse>>(result.Items), result.HasNextPage, page, size);
    }
}
