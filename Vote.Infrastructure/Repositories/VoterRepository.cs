using Microsoft.EntityFrameworkCore;
using Vote.Application.Abstraction.Persistence.Repository;
using Vote.Domain.Entities;
using Vote.Infrastructure.Persistence;

namespace Vote.Infrastructure.Repositories;

public class VoterRepository(ApplicationDbContext context) : IVoterRepository
{
    public async Task<Voter> FindByIdentity(string identity)
    {
        var entity = await context.Voters.FirstOrDefaultAsync(f => f.Identifier == identity);
        if (entity == null) throw new KeyNotFoundException("Voter not found");
        return entity;
    }

    public Task<Voter?> FindByIdAsync(Guid id, CancellationToken cancellationToken) =>
        context.Voters.SingleOrDefaultAsync(voter => voter.Id == id, cancellationToken);

}
