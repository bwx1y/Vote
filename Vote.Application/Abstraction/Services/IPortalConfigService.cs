using Vote.Application.UseCases.Portal.Common;

namespace Vote.Application.Abstraction.Services;

public interface IPortalConfigService
{
    Task<PortalElectionInfo> GetElectionBySlugAsync(string slug, CancellationToken cancellationToken);
}
