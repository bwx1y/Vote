using Vote.Domain.Enums;

namespace Vote.Application.UseCases.Voters.Common;

public sealed record VoterElectionParticipation(
    Guid ElectionId,
    string Title,
    string Slug,
    ElectionStatus Status,
    bool HasVoted,
    DateTime? VotedAt);

public sealed record VoterDetailsResponse(
    Guid Id,
    string Identifier,
    string FullName,
    string GroupLabel,
    DateTime CreatedAt,
    IReadOnlyCollection<VoterElectionParticipation> Elections);
