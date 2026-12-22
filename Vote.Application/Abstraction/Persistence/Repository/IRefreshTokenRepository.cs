using Vote.Domain.Entities;

namespace Vote.Application.Abstraction.Persistence.Repository;

public interface IRefreshTokenRepository
{
    Task AddAsync(RefreshToken token, CancellationToken cancellationToken);
    Task<RefreshToken?> FindActiveAsync(Guid id, string hash, DateTime now, CancellationToken cancellationToken);
    Task<bool> RevokeOwnedAsync(Guid id, string hash, Guid ownerId, bool isAdmin, DateTime now, CancellationToken cancellationToken);
    Task RevokeAllActiveForOwnerAsync(Guid ownerId, bool isAdmin, DateTime now, CancellationToken cancellationToken);
    Task<bool> TryRotateAsync(RefreshToken current, RefreshToken replacement, DateTime now, CancellationToken cancellationToken);
}