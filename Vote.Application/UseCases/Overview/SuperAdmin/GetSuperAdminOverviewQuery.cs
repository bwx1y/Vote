using MediatR;
using Vote.Application.Abstraction.Persistence.Repository;
using Vote.Domain.Enums;

namespace Vote.Application.UseCases.Overview.SuperAdmin;

public sealed record GetSuperAdminOverviewQuery(ElectionStatus? Status, string? Search)
    : IRequest<SuperAdminOverviewResponse>;

public sealed class GetSuperAdminOverviewHandler(IOverviewRepository overviewRepository)
    : IRequestHandler<GetSuperAdminOverviewQuery, SuperAdminOverviewResponse>
{
    public Task<SuperAdminOverviewResponse> Handle(
        GetSuperAdminOverviewQuery request,
        CancellationToken cancellationToken)
    {
        return overviewRepository.GetSuperAdminOverviewAsync(
            request.Status,
            request.Search,
            cancellationToken);
    }
}
