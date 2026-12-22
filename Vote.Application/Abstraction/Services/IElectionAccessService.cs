namespace Vote.Application.Abstraction.Services;

public interface IElectionAccessService
{
    Task EnsureCanManageAsync(Guid electionId, Guid adminId, bool isSuperAdmin, CancellationToken cancellationToken);
}
