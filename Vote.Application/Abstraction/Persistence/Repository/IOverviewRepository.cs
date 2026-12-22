using Vote.Application.UseCases.Overview.Admin;
using Vote.Application.UseCases.Overview.SuperAdmin;
using Vote.Domain.Enums;

namespace Vote.Application.Abstraction.Persistence.Repository;

public interface IOverviewRepository
{
    Task<AdminOverviewResponse> GetAdminOverviewAsync(
        Guid adminId,
        Guid? electionId,
        CancellationToken cancellationToken);

    Task<SuperAdminOverviewResponse> GetSuperAdminOverviewAsync(
        ElectionStatus? status,
        string? search,
        CancellationToken cancellationToken);
}
