using MediatR;
using Vote.Application.Abstraction.Persistence.Repository;

namespace Vote.Application.UseCases.ElectionAdmins.Command.Remove;

public sealed record RemoveElectionAdminCommand(Guid ElectionId, Guid AdminId) : IRequest;

public sealed class RemoveElectionAdminHandler(IElectionAdminRepository electionAdmins)
    : IRequestHandler<RemoveElectionAdminCommand>
{
    public async Task Handle(RemoveElectionAdminCommand request, CancellationToken cancellationToken)
    {
        var electionAdmin = await electionAdmins.FindAsync(request.ElectionId, request.AdminId, cancellationToken)
                            ?? throw new KeyNotFoundException("Election admin not found.");

        await electionAdmins.DeleteAsync(electionAdmin, cancellationToken);
    }
}
