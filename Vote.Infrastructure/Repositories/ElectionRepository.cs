using Microsoft.EntityFrameworkCore;
using Vote.Application.Abstraction.Persistence.Repository;
using Vote.Domain.Entities;
using Vote.Infrastructure.Persistence;

namespace Vote.Infrastructure.Repositories;

public class ElectionRepository(ApplicationDbContext context): IElectionRepository
{
    public async Task<Election> FindById(Guid id)
    {
        var entity = await context.Elections.FindAsync(id);
        if (entity is null) throw new KeyNotFoundException("Election not found");
        
        return entity;
    }

    public Task<Election?> FindBySlug(string slug)
    {
        return context.Elections.AsNoTracking().FirstOrDefaultAsync(election => election.Slug == slug);
    }
}