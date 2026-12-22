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

    public async Task<bool> RevokeOwnedAsync(
        Guid id,
        string hash,
        Guid ownerId,
        bool isAdmin,
        DateTime now,
        CancellationToken cancellationToken)
    {
        var token = await context.RefreshTokens.SingleOrDefaultAsync(token =>
            token.Id == id && token.TokenHash == hash &&
            (isAdmin ? token.AdminId == ownerId : token.VoterId == ownerId), cancellationToken);
        if (token is null)
            return false;

        if (!token.IsRevoked)
        {
            token.Revoke(now);
            try
            {
                await context.SaveChangesAsync(cancellationToken);
            }
            catch (DbUpdateConcurrencyException)
            {
                // A concurrent logout already revoked this token.
            }
        }

        return true;
    }

    public async Task RevokeAllActiveForOwnerAsync(
        Guid ownerId,
        bool isAdmin,
        DateTime now,
        CancellationToken cancellationToken)
    {
        var tokens = await context.RefreshTokens
            .Where(token => token.RevokedAtUtc == null && token.ExpiresAtUtc > now &&
                            (isAdmin ? token.AdminId == ownerId : token.VoterId == ownerId))
            .ToListAsync(cancellationToken);
        foreach (var token in tokens)
            token.Revoke(now);

        await context.SaveChangesAsync(cancellationToken);
    }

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
