using Vote.Domain.Entities;

namespace Vote.Application.Abstraction.Persistence.Repository;

public interface IElectionRepository
{
    Task<Election> FindById(Guid id);
    Task<Election?> FindBySlug(string slug);
}