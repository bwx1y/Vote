using Vote.Application.UseCases.Sessions.Common;

namespace Vote.Application.Abstraction.Services;

public interface ISessionManagementService
{
    Task<SessionPage> GetAsync(
        int page,
        int pageSize,
        string? ownerType,
        bool activeOnly,
        CancellationToken cancellationToken);

    Task RevokeAsync(Guid id, CancellationToken cancellationToken);
}
