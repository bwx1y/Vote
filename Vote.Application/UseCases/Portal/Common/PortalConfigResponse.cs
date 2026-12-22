using Vote.Domain.Enums;
using Vote.Domain.ValueObjects;

namespace Vote.Application.UseCases.Portal.Common;

public sealed record PortalElectionInfo(
    Guid Id,
    string Title,
    string Slug,
    ElectionStatus Status,
    DateTime StartAt,
    DateTime EndAt,
    ElectionPortalSettings PortalSettings);

public sealed record PortalConfigResponse(string PortalType, PortalElectionInfo? Election);
