using Vote.Domain.Entities;

namespace Vote.Application.Abstraction.Persistence.Caching;

public interface IElectionSlugCache
{
    Task<Election?> GetBySlugAsync(string slug);
    Task InvalidateAsync(string slug);
}