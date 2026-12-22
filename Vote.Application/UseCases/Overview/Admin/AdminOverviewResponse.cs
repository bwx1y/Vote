using System.Text.Json.Serialization;
using Vote.Application.UseCases.Overview.Common;
using Vote.Domain.Enums;

namespace Vote.Application.UseCases.Overview.Admin;

public sealed record AdminOverviewResponse(
    AdminOverviewSummaryResponse Summary,
    IReadOnlyCollection<AdminOverviewElectionResponse> Elections,
    IReadOnlyCollection<AdminReadinessAlertResponse> ReadinessAlerts,
    IReadOnlyCollection<HourlyVoteTrendItemResponse> HourlyVoteTrend,
    IReadOnlyCollection<ActiveLiveCountElectionResponse> ActiveLiveCounts,
    IReadOnlyCollection<VoterGroupCountResponse> VoterGroups);

public sealed record AdminOverviewSummaryResponse(
    AssignedElectionsCountResponse AssignedElections,
    int TotalRegisteredVoters,
    int TotalVotesCast,
    double TurnoutPercentage,
    int TotalCandidates);

public sealed record AssignedElectionsCountResponse(
    int Total,
    int Active,
    int Draft,
    int Closed);

public sealed record AdminOverviewElectionResponse(
    Guid Id,
    string Title,
    string Slug,
    [property: JsonConverter(typeof(JsonStringEnumConverter))] ElectionStatus Status,
    DateTime StartAt,
    DateTime EndAt,
    DateTime AssignedAt,
    int CandidatesCount,
    int VotersCount,
    int VotesCount,
    string PortalTitle,
    string ThemePreset);

public sealed record AdminReadinessAlertResponse(
    Guid ElectionId,
    string ElectionTitle,
    string Code,
    string Message);

public sealed record ActiveLiveCountElectionResponse(
    Guid ElectionId,
    string ElectionTitle,
    int TotalVotes,
    IReadOnlyCollection<ActiveLiveCountCandidateResponse> Candidates);

public sealed record ActiveLiveCountCandidateResponse(
    Guid Id,
    int OrderNumber,
    string Name,
    string PictureUrl,
    int Votes);

public sealed record VoterGroupCountResponse(
    string GroupLabel,
    int Count);
