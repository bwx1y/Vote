using Microsoft.Extensions.Caching.Memory;
using Vote.Application.Abstraction.Persistence.Caching;
using Vote.Application.Abstraction.Persistence.Repository;
using Vote.Domain.Entities;

namespace Vote.Infrastructure.Caching;

public class MemoryElectionSlugCache(IMemoryCache cache, IElectionRepository repository) : IElectionSlugCache
{
    private static string BuildKey(string slug) => $"election-slug:{slug}";

    public Task<Election?> GetBySlugAsync(string slug)
    {
        var normalized = slug.Trim().ToLowerInvariant();

        return cache.GetOrCreateAsync(BuildKey(normalized), async entry =>
        {
            var election = await repository.FindBySlug(normalized);

            entry.AbsoluteExpirationRelativeToNow = election is null
                ? TimeSpan.FromSeconds(30)
                : TimeSpan.FromMinutes(5);

            return election;
        });
    }

    public Task InvalidateAsync(string slug)
    {
        cache.Remove(BuildKey(slug.Trim().ToLowerInvariant()));
        return Task.CompletedTask;
    }
}