using Microsoft.EntityFrameworkCore;
using Vote.Application.Abstraction.Persistence.Repository;
using Vote.Domain.Entities;
using Vote.Infrastructure.Persistence;

namespace Vote.Infrastructure.Repositories;

public class RefreshTokenRepository(ApplicationDbContext context) : IRefreshTokenRepository
{
    public async Task AddAsync(RefreshToken token, CancellationToken cancellationToken)
    {
        context.RefreshTokens.Add(token);
        await context.SaveChangesAsync(cancellationToken);
    }

    public Task<RefreshToken?> FindActiveAsync(Guid id, string hash, DateTime now, CancellationToken cancellationToken) =>
        context.RefreshTokens
            .Include(token => token.Admin)
            .Include(token => token.Voter)
            .SingleOrDefaultAsync(token => token.Id == id && token.TokenHash == hash &&
                                           token.RevokedAtUtc == null && token.ExpiresAtUtc > now, cancellationToken);

    public async Task<bool> TryRotateAsync(RefreshToken current, RefreshToken replacement, DateTime now, CancellationToken cancellationToken)
    {
        current.Revoke(now);
        try
        {
            await AddAsync(replacement, cancellationToken);
            return true;
        }
        catch (DbUpdateConcurrencyException)
        {
            return false;
        }
    }
}
