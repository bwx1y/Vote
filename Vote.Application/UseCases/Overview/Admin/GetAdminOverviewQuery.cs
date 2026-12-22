using MediatR;
using Vote.Application.Abstraction.Persistence.Repository;

namespace Vote.Application.UseCases.Overview.Admin;

public sealed record GetAdminOverviewQuery(Guid AdminId, Guid? ElectionId) : IRequest<AdminOverviewResponse>;

public sealed class GetAdminOverviewHandler(IOverviewRepository overviewRepository)
    : IRequestHandler<GetAdminOverviewQuery, AdminOverviewResponse>
{
    public Task<AdminOverviewResponse> Handle(
        GetAdminOverviewQuery request,
        CancellationToken cancellationToken)
    {
        return overviewRepository.GetAdminOverviewAsync(
            request.AdminId,
            request.ElectionId,
            cancellationToken);
    }
}
