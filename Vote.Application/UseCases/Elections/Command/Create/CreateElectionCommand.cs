using MapsterMapper;
using MediatR;
using Vote.Application.Abstraction.Persistence.Repository;
using Vote.Application.UseCases.Elections.Common;
using Vote.Domain.Entities;
using Vote.Domain.Enums;

namespace Vote.Application.UseCases.Elections.Command.Create;

public sealed record CreateElectionCommand(
    string Title,
    string Slug,
    ElectionStatus Status,
    DateTime StartAt,
    DateTime EndAt,
    ElectionPortalSettingsInput? PortalSettings) : IRequest<ElectionResponse>;

public sealed class CreateElectionHandler(IElectionRepository elections, IMapper mapper)
    : IRequestHandler<CreateElectionCommand, ElectionResponse>
{
    public async Task<ElectionResponse> Handle(CreateElectionCommand request, CancellationToken cancellationToken)
    {
        var title = ElectionValidation.RequireTitle(request.Title);
        var slug = ElectionValidation.RequireSlug(request.Slug);
        ElectionValidation.EnsureValidSchedule(request.StartAt, request.EndAt);

        var portalSettings = request.PortalSettings?.ToDomain();

        var election = Election.Create(
            title,
            slug,
            request.Status,
            request.StartAt,
            request.EndAt,
            portalSettings);

        if (!await elections.TryAddAsync(election, cancellationToken))
            throw new ElectionConflictException("Election slug is already in use.");

        return mapper.Map<ElectionResponse>(election);
    }
}
