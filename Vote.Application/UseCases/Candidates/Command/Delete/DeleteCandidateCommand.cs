using MediatR;
using Vote.Application.Abstraction.Common.Exceptions;
using Vote.Application.Abstraction.Persistence.Repository;

namespace Vote.Application.UseCases.Candidates.Command.Delete;

public sealed record DeleteCandidateCommand(Guid ElectionId, Guid AdminId, bool IsSuperAdmin, Guid Id) : IRequest;

public sealed class DeleteCandidateHandler(
    IElectionRepository elections,
    IElectionAdminRepository electionAdmins,
    ICandidateRepository candidates) : IRequestHandler<DeleteCandidateCommand>
{
    public async Task Handle(DeleteCandidateCommand request, CancellationToken cancellationToken)
    {
        await elections.FindById(request.ElectionId);
        if (!request.IsSuperAdmin &&
            await electionAdmins.FindAsync(request.ElectionId, request.AdminId, cancellationToken) is null)
            throw new ForbiddenAccessException("You are not assigned to this election.");

        var candidate = await candidates.FindByIdAsync(request.ElectionId, request.Id, cancellationToken)
                        ?? throw new KeyNotFoundException("Candidate not found.");

        await candidates.DeleteAsync(candidate, cancellationToken);
    }
}
