using Vote.Application.UseCases.Voters.Common;

namespace Vote.Application.UseCases.ElectionVoters.Common;

public sealed record ElectionVoterListItem(
    Guid ElectionVoterId,
    Guid VoterId,
    string Identifier,
    string FullName,
    string GroupLabel,
    DateTime RegisteredAt);

public sealed record ElectionVoterPage(
    IReadOnlyCollection<ElectionVoterListItem> Items,
    int TotalCount,
    int Page,
    int PageSize);

public sealed record ElectionVoterImportResult(
    int TotalRows,
    int NewVotersCreated,
    int AssignedToElection,
    int SkippedCount,
    IReadOnlyCollection<VoterImportError> Errors);

public sealed record ElectionVoterAssignmentResult(int AddedCount, int SkippedCount);
