using System.Text.Json.Serialization;
using Vote.Application.UseCases.Elections.Common;
using Vote.Domain.Enums;

namespace Vote.Application.UseCases.Elections.Command.Create;

[JsonUnmappedMemberHandling(JsonUnmappedMemberHandling.Disallow)]
public sealed record CreateElectionRequest(
    string Title,
    string Slug,
    ElectionStatus Status,
    DateTime StartAt,
    DateTime EndAt,
    ElectionPortalSettingsInput? PortalSettings = null);
