using Vote.Application.UseCases.Elections.Common;

namespace Vote.Application.Abstraction.Services;

public interface IAdminElectionService
{
    Task<IReadOnlyCollection<AdminElectionItem>> GetAsync(Guid adminId, bool isSuperAdmin, CancellationToken cancellationToken);
}
