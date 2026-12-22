using Microsoft.EntityFrameworkCore;
using Vote.Application.Abstraction.Services;
using Vote.Application.UseCases.Sessions.Common;
using Vote.Infrastructure.Persistence;

namespace Vote.Infrastructure.Services;

public sealed class SessionManagementService(ApplicationDbContext context) : ISessionManagementService
{
    public async Task<SessionPage> GetAsync(
        int page,
        int pageSize,
        string? ownerType,
        bool activeOnly,
        CancellationToken cancellationToken)
    {
        page = Math.Max(1, page);
        pageSize = Math.Clamp(pageSize, 1, 100);
        var owner = ownerType?.Trim();
        if (!string.IsNullOrWhiteSpace(owner) &&
            !string.Equals(owner, "Admin", StringComparison.OrdinalIgnoreCase) &&
            !string.Equals(owner, "Voter", StringComparison.OrdinalIgnoreCase))
        {
            throw new ArgumentException("ownerType must be Admin or Voter.");
        }

        var now = DateTime.UtcNow;
        var query = context.RefreshTokens.IgnoreQueryFilters().AsNoTracking();
        if (activeOnly)
            query = query.Where(token => token.RevokedAtUtc == null && token.ExpiresAtUtc > now);

        if (string.Equals(owner, "Admin", StringComparison.OrdinalIgnoreCase))
            query = query.Where(token => token.AdminId.HasValue);
        else if (string.Equals(owner, "Voter", StringComparison.OrdinalIgnoreCase))
            query = query.Where(token => token.VoterId.HasValue);

        var totalCount = await query.CountAsync(cancellationToken);
        var skip = (int)Math.Min((long)(page - 1) * pageSize, int.MaxValue);
        var items = await query
            .OrderByDescending(token => token.CreatedAt)
            .ThenBy(token => token.Id)
            .Skip(skip)
            .Take(pageSize)
            .Select(token => new SessionListItem(
                token.Id,
                token.AdminId.HasValue ? "Admin" : "Voter",
                token.AdminId ?? token.VoterId ?? Guid.Empty,
                token.AdminId.HasValue ? token.Admin!.Username : token.Voter!.FullName,
                token.CreatedAt,
                token.ExpiresAtUtc,
                token.RevokedAtUtc,
                token.RevokedAtUtc == null && token.ExpiresAtUtc > now))
            .ToListAsync(cancellationToken);

        return new SessionPage(items, totalCount, page, pageSize);
    }

    public async Task RevokeAsync(Guid id, CancellationToken cancellationToken)
    {
        var token = await context.RefreshTokens.IgnoreQueryFilters()
                        .SingleOrDefaultAsync(item => item.Id == id, cancellationToken)
                    ?? throw new KeyNotFoundException("Session not found.");

        if (!token.IsRevoked)
            token.Revoke(DateTime.UtcNow);

        await context.SaveChangesAsync(cancellationToken);
    }
}
