namespace Vote.Application.UseCases.Voters.Common;

public sealed record VoterListItem(
    Guid Id,
    string Identifier,
    string FullName,
    string GroupLabel,
    int ElectionsCount,
    DateTime CreatedAt);

public sealed record VoterPage(
    IReadOnlyCollection<VoterListItem> Items,
    int TotalCount,
    int Page,
    int PageSize);

public sealed record VoterGroupCount(string GroupLabel, int Count);

public sealed record VoterImportRow(
    int RowNumber,
    string? Identifier,
    string? FullName,
    string? GroupLabel,
    string? Password,
    string? ParseError = null);

public sealed record VoterImportError(int RowNumber, string Identifier, string Reason);

public sealed record VoterImportResult(
    int TotalRows,
    int InsertedCount,
    int SkippedCount,
    IReadOnlyCollection<VoterImportError> Errors);

public sealed class VoterConflictException(string message) : Exception(message);
