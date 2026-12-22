namespace Vote.Application.UseCases.Sessions.Common;

public sealed record SessionListItem(
    Guid Id,
    string OwnerType,
    Guid OwnerId,
    string OwnerLabel,
    DateTime CreatedAt,
    DateTime ExpiresAtUtc,
    DateTime? RevokedAtUtc,
    bool IsActive);

public sealed record SessionPage(
    IReadOnlyCollection<SessionListItem> Items,
    int TotalCount,
    int Page,
    int PageSize);
