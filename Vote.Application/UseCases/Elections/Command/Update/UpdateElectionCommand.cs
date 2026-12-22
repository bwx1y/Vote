using MapsterMapper;
using MediatR;
using Vote.Application.Abstraction.Persistence.Repository;
using Vote.Application.UseCases.Elections.Common;
using Vote.Domain.Enums;

namespace Vote.Application.UseCases.Elections.Command.Update;

public sealed record UpdateElectionCommand(
    Guid Id,
    string? Title,
    string? Slug,
    ElectionStatus? Status,
    DateTime? StartAt,
    DateTime? EndAt,
    ElectionPortalSettingsInput? PortalSettings) : IRequest<ElectionResponse>;

public sealed class UpdateElectionHandler(IElectionRepository elections, IMapper mapper)
    : IRequestHandler<UpdateElectionCommand, ElectionResponse>
{
    public async Task<ElectionResponse> Handle(UpdateElectionCommand request, CancellationToken cancellationToken)
    {
        var election = await elections.FindByIdAsync(request.Id, cancellationToken)
                       ?? throw new KeyNotFoundException("Election not found.");

        if (request.Title is null &&
            request.Slug is null &&
            request.Status is null &&
            request.StartAt is null &&
            request.EndAt is null &&
            request.PortalSettings is null)
        {
            throw new ArgumentException("Provide at least one field to update.");
        }

        var hasElectionFieldUpdate =
            request.Title is not null ||
            request.Slug is not null ||
            request.Status is not null ||
            request.StartAt is not null ||
            request.EndAt is not null;

        if (hasElectionFieldUpdate)
        {
            var title = request.Title is not null
                ? ElectionValidation.RequireTitle(request.Title)
                : election.Title;
            var slug = request.Slug is not null
                ? ElectionValidation.RequireSlug(request.Slug)
                : election.Slug;
            var status = request.Status ?? election.Status;
            var startAt = request.StartAt ?? election.StartAt;
            var endAt = request.EndAt ?? election.EndAt;

            ElectionValidation.EnsureValidSchedule(startAt, endAt);
            election.Update(title, slug, status, startAt, endAt);
        }

        if (request.PortalSettings is not null)
        {
            election.UpdatePortalSettings(request.PortalSettings.ToDomain());
        }

        if (!await elections.TryUpdateAsync(election, cancellationToken))
            throw new ElectionConflictException("Election slug is already in use.");

        return mapper.Map<ElectionResponse>(election);
    }
}
