using MapsterMapper;
using MediatR;
using Vote.Application.Abstraction.Persistence.Repository;
using Vote.Application.UseCases.ElectionAdmins.Common;
using Vote.Domain.Entities;

namespace Vote.Application.UseCases.ElectionAdmins.Command.Assign;

public sealed record AssignElectionAdminCommand(Guid ElectionId, Guid AdminId) : IRequest<ElectionAdminResponse>;

public sealed class AssignElectionAdminHandler(
    IElectionRepository elections,
    IAdminRepository admins,
    IElectionAdminRepository electionAdmins,
    IMapper mapper) : IRequestHandler<AssignElectionAdminCommand, ElectionAdminResponse>
{
    public async Task<ElectionAdminResponse> Handle(
        AssignElectionAdminCommand request,
        CancellationToken cancellationToken)
    {
        var election = await elections.FindById(request.ElectionId);
        var admin = await admins.FindByIdAsync(request.AdminId, cancellationToken)
                    ?? throw new KeyNotFoundException("User not found.");

        var electionAdmin = ElectionAdmin.Create(admin, election);

        if (!await electionAdmins.TryAddAsync(electionAdmin, cancellationToken))
            throw new ElectionAdminConflictException("Admin is already assigned to this election.");

        return mapper.Map<ElectionAdminResponse>(electionAdmin);
    }
}
