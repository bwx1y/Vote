using System.Text.Json.Serialization;
using Vote.Application.UseCases.Elections.Common;
using Vote.Domain.Enums;

namespace Vote.Application.UseCases.Elections.Command.Update;

[JsonUnmappedMemberHandling(JsonUnmappedMemberHandling.Disallow)]
public sealed record UpdateElectionRequest(
    string? Title = null,
    string? Slug = null,
    ElectionStatus? Status = null,
    DateTime? StartAt = null,
    DateTime? EndAt = null,
    ElectionPortalSettingsInput? PortalSettings = null);
