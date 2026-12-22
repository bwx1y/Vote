using Vote.Domain.Enums;

namespace Vote.Application.UseCases.Votes.Common;

public sealed record VoteStatusResponse(
    Guid ElectionId,
    ElectionStatus ElectionStatus,
    DateTime StartAt,
    DateTime EndAt,
    bool HasVoted,
    DateTime? VotedAt,
    bool CanVote);

public sealed record VoteReceipt(Guid ElectionId, DateTime VotedAt);

public sealed record ElectionCandidateResult(
    Guid Id,
    int OrderNumber,
    string Name,
    string PictureUrl,
    int Votes,
    decimal Percentage);

public sealed record ElectionResultsResponse(
    Guid ElectionId,
    string Title,
    ElectionStatus Status,
    DateTime StartAt,
    DateTime EndAt,
    int TotalRegisteredVoters,
    int TotalVotesCast,
    decimal TurnoutPercentage,
    IReadOnlyCollection<ElectionCandidateResult> Candidates);

public sealed class ElectionVotingConflictException(string message) : Exception(message);
