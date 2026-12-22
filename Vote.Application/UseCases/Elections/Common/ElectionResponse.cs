using System.Text.Json.Serialization;
using Vote.Domain.Enums;
using Vote.Domain.ValueObjects;

namespace Vote.Application.UseCases.Elections.Common;

public sealed class ElectionResponse
{
    public Guid Id { get; init; }
    public string Title { get; init; } = string.Empty;
    public string Slug { get; init; } = string.Empty;

    [JsonConverter(typeof(JsonStringEnumConverter))]
    public ElectionStatus Status { get; init; }

    public DateTime StartAt { get; init; }
    public DateTime EndAt { get; init; }
    public ElectionPortalSettings PortalSettings { get; init; } = new();
    public DateTime CreatedAt { get; init; }
    public DateTime? ModifiedAt { get; init; }
}
