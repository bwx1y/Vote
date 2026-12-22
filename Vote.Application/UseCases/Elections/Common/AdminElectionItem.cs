using Vote.Domain.Enums;

namespace Vote.Application.UseCases.Elections.Common;

public sealed record AdminElectionItem(
    Guid Id,
    string Title,
    string Slug,
    ElectionStatus Status,
    DateTime StartAt,
    DateTime EndAt,
    DateTime? AssignedAt);
