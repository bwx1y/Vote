using Vote.Application.Abstraction.Services;
using Vote.Application.UseCases.Portal.Common;
using Vote.Application.Abstraction.Persistence.Repository;

namespace Vote.Infrastructure.Services;

public sealed class PortalConfigService(IElectionRepository elections) : IPortalConfigService
{
    public async Task<PortalElectionInfo> GetElectionBySlugAsync(string slug, CancellationToken cancellationToken)
    {
        var election = await elections.FindBySlug(slug);
        return election is null
            ? throw new KeyNotFoundException("Election not found.")
            : new PortalElectionInfo(
                election.Id,
                election.Title,
                election.Slug,
                election.Status,
                election.StartAt,
                election.EndAt,
                election.PortalSettings);
    }
}
