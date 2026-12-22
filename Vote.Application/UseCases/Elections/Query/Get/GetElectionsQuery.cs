using MapsterMapper;
using MediatR;
using Vote.Application.Abstraction.Persistence.Repository;
using Vote.Application.UseCases.Elections.Common;
using Vote.Domain.Enums;

namespace Vote.Application.UseCases.Elections.Query.Get;

public sealed record GetElectionsQuery(int Page, int Limit, ElectionStatus? Status, string? Search)
    : IRequest<(ICollection<ElectionResponse> Items, bool HasNextPage, int Page, int PageSize)>;

public sealed class GetElectionsHandler(IElectionRepository elections, IMapper mapper)
    : IRequestHandler<GetElectionsQuery, (ICollection<ElectionResponse> Items, bool HasNextPage, int Page, int PageSize)>
{
    public async Task<(ICollection<ElectionResponse> Items, bool HasNextPage, int Page, int PageSize)> Handle(
        GetElectionsQuery request,
        CancellationToken cancellationToken)
    {
        var page = Math.Max(1, request.Page);
        var size = Math.Clamp(request.Limit, 1, 100);

        var result = await elections.FindAllAsync(
            page,
            size,
            request.Status,
            request.Search,
            cancellationToken);

        return (mapper.Map<ICollection<ElectionResponse>>(result.Items), result.HasNextPage, page, size);
    }
}
