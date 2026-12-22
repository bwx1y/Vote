using System.Text.Json.Serialization;
using Vote.Application.UseCases.Overview.Common;
using Vote.Domain.Enums;

namespace Vote.Application.UseCases.Overview.SuperAdmin;

public sealed record SuperAdminOverviewResponse(
    SuperAdminOverviewSummaryResponse Summary,
    IReadOnlyCollection<SuperAdminOverviewElectionResponse> Elections,
    IReadOnlyCollection<SuperAdminHealthAlertResponse> HealthAlerts,
    IReadOnlyCollection<HourlyVoteTrendItemResponse> HourlyVoteTrend,
    IReadOnlyCollection<RecentActiveSessionResponse> RecentActiveSessions);

public sealed record SuperAdminOverviewSummaryResponse(
    ElectionStatusCountResponse Elections,
    SuperAdminVoterSummaryResponse Voters,
    SuperAdminVoteSummaryResponse Votes,
    SuperAdminAdminSummaryResponse Admins,
    SuperAdminActiveSessionSummaryResponse ActiveSessions);

public sealed record ElectionStatusCountResponse(
    int Total,
    int Active,
    int Draft,
    int Closed);

public sealed record SuperAdminVoterSummaryResponse(
    int TotalMasterVoters,
    int ActiveElectionDpt);

public sealed record SuperAdminVoteSummaryResponse(
    int TotalAllTime,
    int ActiveElectionVotes,
    double ActiveTurnoutPercentage);

public sealed record SuperAdminAdminSummaryResponse(
    int Total,
    int SuperAdmins,
    int RegularAdmins);

public sealed record SuperAdminActiveSessionSummaryResponse(
    int Total,
    int AdminSessions,
    int VoterSessions);

public sealed record SuperAdminOverviewElectionResponse(
    Guid Id,
    string Title,
    string Slug,
    [property: JsonConverter(typeof(JsonStringEnumConverter))] ElectionStatus Status,
    DateTime StartAt,
    DateTime EndAt,
    int AdminsCount,
    int CandidatesCount,
    int VotersCount,
    int VotesCount,
    double TurnoutPercentage,
    string PortalTitle,
    string ThemePreset);

public sealed record SuperAdminHealthAlertResponse(
    Guid ElectionId,
    string ElectionTitle,
    string Slug,
    string Severity,
    string Code,
    string Message);

public sealed record RecentActiveSessionResponse(
    Guid Id,
    string OwnerType,
    string OwnerLabel,
    DateTime CreatedAt,
    DateTime ExpiresAtUtc);
