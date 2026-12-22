using MapsterMapper;
using MediatR;
using Vote.Application.Abstraction.Common.Exceptions;
using Vote.Application.Abstraction.Persistence.Repository;
using Vote.Application.UseCases.Elections.Common;

namespace Vote.Application.UseCases.Elections.Command.UpdatePortalSettings;

public sealed record UpdateElectionPortalSettingsCommand(
    Guid ElectionId,
    Guid AdminId,
    bool IsSuperAdmin,
    ElectionPortalSettingsInput PortalSettings) : IRequest<ElectionResponse>;

public sealed class UpdateElectionPortalSettingsHandler(
    IElectionRepository elections,
    IElectionAdminRepository electionAdmins,
    IMapper mapper) : IRequestHandler<UpdateElectionPortalSettingsCommand, ElectionResponse>
{
    public async Task<ElectionResponse> Handle(
        UpdateElectionPortalSettingsCommand request,
        CancellationToken cancellationToken)
    {
        var election = await elections.FindByIdAsync(request.ElectionId, cancellationToken)
                       ?? throw new KeyNotFoundException("Election not found.");

        if (!request.IsSuperAdmin &&
            await electionAdmins.FindAsync(request.ElectionId, request.AdminId, cancellationToken) is null)
            throw new ForbiddenAccessException("You are not assigned to this election.");

        election.UpdatePortalSettings(request.PortalSettings.ToDomain());

        await elections.TryUpdateAsync(election, cancellationToken);

        return mapper.Map<ElectionResponse>(election);
    }
}
