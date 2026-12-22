using MediatR;
using Vote.Application.Abstraction.Persistence.Repository;

namespace Vote.Application.UseCases.Elections.Command.Delete;

public sealed record DeleteElectionCommand(Guid Id) : IRequest;

public sealed class DeleteElectionHandler(IElectionRepository elections) : IRequestHandler<DeleteElectionCommand>
{
    public async Task Handle(DeleteElectionCommand request, CancellationToken cancellationToken)
    {
        var election = await elections.FindByIdAsync(request.Id, cancellationToken)
                       ?? throw new KeyNotFoundException("Election not found.");

        await elections.DeleteAsync(election, cancellationToken);
    }
}
