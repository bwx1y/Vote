namespace Vote.Application.UseCases.Voters.Common;

public sealed record VoterResponse(
    Guid Id,
    string Identifier,
    string FullName,
    string GroupLabel,
    bool? HasVoted,
    DateTime? VotedAt,
    DateTime CreatedAt);
