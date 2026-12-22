using Microsoft.EntityFrameworkCore;
using Vote.Application.Abstraction.Common.Exceptions;
using Vote.Application.Abstraction.Persistence.Repository;
using Vote.Application.UseCases.Overview.Admin;
using Vote.Application.UseCases.Overview.Common;
using Vote.Application.UseCases.Overview.SuperAdmin;
using Vote.Domain.Enums;
using Vote.Domain.ValueObjects;
using Vote.Infrastructure.Persistence;

namespace Vote.Infrastructure.Repositories;

public sealed class OverviewRepository(ApplicationDbContext context) : IOverviewRepository
{
    public async Task<AdminOverviewResponse> GetAdminOverviewAsync(
        Guid adminId,
        Guid? electionId,
        CancellationToken cancellationToken)
    {
        var utcNow = DateTime.UtcNow;

        var assignedElections = await context.ElectionAdmins
            .AsNoTracking()
            .Where(ea => ea.AdminId == adminId)
            .Select(ea => new
            {
                ea.ElectionId,
                ea.AssignedAt,
                ea.Election.Title,
                ea.Election.Slug,
                ea.Election.Status,
                ea.Election.StartAt,
                ea.Election.EndAt,
                ea.Election.PortalSettings
            })
            .ToListAsync(cancellationToken);

        if (electionId.HasValue && assignedElections.All(e => e.ElectionId != electionId.Value))
            throw new ForbiddenAccessException("You are not assigned to this election.");

        var scopedElections = electionId.HasValue
            ? assignedElections.Where(e => e.ElectionId == electionId.Value).ToList()
            : assignedElections;

        if (scopedElections.Count == 0)
        {
            return new AdminOverviewResponse(
                new AdminOverviewSummaryResponse(
                    new AssignedElectionsCountResponse(0, 0, 0, 0),
                    0,
                    0,
                    0,
                    0),
                Array.Empty<AdminOverviewElectionResponse>(),
                Array.Empty<AdminReadinessAlertResponse>(),
                BuildEmptyHourlyTrend(utcNow),
                Array.Empty<ActiveLiveCountElectionResponse>(),
                Array.Empty<VoterGroupCountResponse>());
        }

        var scopedElectionIds = scopedElections.Select(e => e.ElectionId).ToList();

        var candidates = await context.Candidates
            .AsNoTracking()
            .Where(c => scopedElectionIds.Contains(c.ElectionId))
            .Select(c => new
            {
                c.Id,
                c.ElectionId,
                c.OrderNumber,
                c.Name,
                c.PictureUrl
            })
            .ToListAsync(cancellationToken);

        var candidateCountByElection = candidates
            .GroupBy(c => c.ElectionId)
            .ToDictionary(g => g.Key, g => g.Count());

        var voterCountByElection = await context.ElectionVoters
            .AsNoTracking()
            .Where(ev => scopedElectionIds.Contains(ev.ElectionId))
            .GroupBy(ev => ev.ElectionId)
            .Select(g => new { ElectionId = g.Key, Count = g.Count() })
            .ToDictionaryAsync(x => x.ElectionId, x => x.Count, cancellationToken);

        var voteCountByElection = await context.Votes
            .AsNoTracking()
            .Where(v => scopedElectionIds.Contains(v.ElectionId))
            .GroupBy(v => v.ElectionId)
            .Select(g => new { ElectionId = g.Key, Count = g.Count() })
            .ToDictionaryAsync(x => x.ElectionId, x => x.Count, cancellationToken);

        var liveCountElections = electionId.HasValue
            ? scopedElections
            : scopedElections.Where(e => e.Status == ElectionStatus.Active).ToList();

        var liveCountElectionIds = liveCountElections.Select(e => e.ElectionId).ToList();

        var candidateVoteCounts = liveCountElectionIds.Count == 0
            ? new Dictionary<(Guid ElectionId, Guid CandidateId), int>()
            : await context.Votes
                .AsNoTracking()
                .Where(v => liveCountElectionIds.Contains(v.ElectionId))
                .GroupBy(v => new { v.ElectionId, v.CandidateId })
                .Select(g => new { g.Key.ElectionId, g.Key.CandidateId, Count = g.Count() })
                .ToDictionaryAsync(
                    x => (x.ElectionId, x.CandidateId),
                    x => x.Count,
                    cancellationToken);

        var windowStartUtc = GetTrendWindowStartUtc(utcNow);
        var hourlyBuckets = await context.Votes
            .AsNoTracking()
            .Where(v => scopedElectionIds.Contains(v.ElectionId) && v.CreatedAt >= windowStartUtc)
            .GroupBy(v => new
            {
                v.CreatedAt.Year,
                v.CreatedAt.Month,
                v.CreatedAt.Day,
                v.CreatedAt.Hour
            })
            .Select(g => new
            {
                g.Key.Year,
                g.Key.Month,
                g.Key.Day,
                g.Key.Hour,
                Count = g.Count()
            })
            .ToListAsync(cancellationToken);

        var hourlyMap = hourlyBuckets.ToDictionary(
            x => new DateTime(x.Year, x.Month, x.Day, x.Hour, 0, 0, DateTimeKind.Utc),
            x => x.Count);

        var voterGroups = await context.ElectionVoters
            .AsNoTracking()
            .Where(ev => scopedElectionIds.Contains(ev.ElectionId))
            .GroupBy(ev => ev.Voter.GroupLabel)
            .Select(g => new VoterGroupCountResponse(g.Key, g.Count()))
            .OrderByDescending(g => g.Count)
            .ThenBy(g => g.GroupLabel)
            .Take(10)
            .ToListAsync(cancellationToken);

        var sortedElections = scopedElections
            .OrderBy(e => GetStatusRank(e.Status))
            .ThenByDescending(e => e.StartAt)
            .ToList();

        var electionItems = sortedElections
            .Select(e =>
            {
                var settings = e.PortalSettings ?? new ElectionPortalSettings();
                var candidatesCount = candidateCountByElection.GetValueOrDefault(e.ElectionId);
                var votersCount = voterCountByElection.GetValueOrDefault(e.ElectionId);
                var votesCount = voteCountByElection.GetValueOrDefault(e.ElectionId);

                return new AdminOverviewElectionResponse(
                    e.ElectionId,
                    e.Title,
                    e.Slug,
                    e.Status,
                    e.StartAt,
                    e.EndAt,
                    e.AssignedAt,
                    candidatesCount,
                    votersCount,
                    votesCount,
                    settings.PortalTitle,
                    settings.ThemePreset);
            })
            .ToList();

        var readinessAlerts = new List<AdminReadinessAlertResponse>();
        var nearStartCutoff = utcNow.AddHours(24);

        foreach (var e in sortedElections)
        {
            var candidatesCount = candidateCountByElection.GetValueOrDefault(e.ElectionId);
            var votersCount = voterCountByElection.GetValueOrDefault(e.ElectionId);
            var logoUrl = e.PortalSettings?.LogoUrl;

            if (candidatesCount < 2)
            {
                readinessAlerts.Add(new AdminReadinessAlertResponse(
                    e.ElectionId,
                    e.Title,
                    "FEW_CANDIDATES",
                    "Election has fewer than 2 candidates."));
            }

            if (votersCount == 0)
            {
                readinessAlerts.Add(new AdminReadinessAlertResponse(
                    e.ElectionId,
                    e.Title,
                    "EMPTY_VOTERS",
                    "Election has no registered voters (DPT)."));
            }

            if (e.Status == ElectionStatus.Draft && e.StartAt <= nearStartCutoff)
            {
                readinessAlerts.Add(new AdminReadinessAlertResponse(
                    e.ElectionId,
                    e.Title,
                    "DRAFT_NEAR_START",
                    "Election is still in Draft status within 24 hours of start time."));
            }

            if (string.IsNullOrWhiteSpace(logoUrl))
            {
                readinessAlerts.Add(new AdminReadinessAlertResponse(
                    e.ElectionId,
                    e.Title,
                    "MISSING_LOGO",
                    "Portal logo URL is not configured."));
            }
        }

        var activeLiveCounts = liveCountElections
            .OrderBy(e => GetStatusRank(e.Status))
            .ThenByDescending(e => e.StartAt)
            .Select(e =>
            {
                var electionCandidates = candidates
                    .Where(c => c.ElectionId == e.ElectionId)
                    .OrderBy(c => c.OrderNumber)
                    .ThenBy(c => c.Name)
                    .Select(c => new ActiveLiveCountCandidateResponse(
                        c.Id,
                        c.OrderNumber,
                        c.Name,
                        c.PictureUrl,
                        candidateVoteCounts.GetValueOrDefault((e.ElectionId, c.Id))))
                    .ToList();

                return new ActiveLiveCountElectionResponse(
                    e.ElectionId,
                    e.Title,
                    voteCountByElection.GetValueOrDefault(e.ElectionId),
                    electionCandidates);
            })
            .ToList();

        var totalRegisteredVoters = voterCountByElection.Values.Sum();
        var totalVotesCast = voteCountByElection.Values.Sum();
        var summary = new AdminOverviewSummaryResponse(
            new AssignedElectionsCountResponse(
                scopedElections.Count,
                scopedElections.Count(e => e.Status == ElectionStatus.Active),
                scopedElections.Count(e => e.Status == ElectionStatus.Draft),
                scopedElections.Count(e => e.Status == ElectionStatus.Closed)),
            totalRegisteredVoters,
            totalVotesCast,
            CalculateTurnout(totalVotesCast, totalRegisteredVoters),
            candidates.Count);

        return new AdminOverviewResponse(
            summary,
            electionItems,
            readinessAlerts,
            BuildHourlyTrend(windowStartUtc, hourlyMap),
            activeLiveCounts,
            voterGroups);
    }

    public async Task<SuperAdminOverviewResponse> GetSuperAdminOverviewAsync(
        ElectionStatus? status,
        string? search,
        CancellationToken cancellationToken)
    {
        var utcNow = DateTime.UtcNow;

        var allElections = await context.Elections
            .AsNoTracking()
            .Select(e => new
            {
                e.Id,
                e.Title,
                e.Slug,
                e.Status,
                e.StartAt,
                e.EndAt,
                e.CreatedAt,
                e.PortalSettings
            })
            .ToListAsync(cancellationToken);

        var adminCountByElection = await context.ElectionAdmins
            .AsNoTracking()
            .GroupBy(ea => ea.ElectionId)
            .Select(g => new { ElectionId = g.Key, Count = g.Count() })
            .ToDictionaryAsync(x => x.ElectionId, x => x.Count, cancellationToken);

        var candidateCountByElection = await context.Candidates
            .AsNoTracking()
            .GroupBy(c => c.ElectionId)
            .Select(g => new { ElectionId = g.Key, Count = g.Count() })
            .ToDictionaryAsync(x => x.ElectionId, x => x.Count, cancellationToken);

        var voterCountByElection = await context.ElectionVoters
            .AsNoTracking()
            .GroupBy(ev => ev.ElectionId)
            .Select(g => new { ElectionId = g.Key, Count = g.Count() })
            .ToDictionaryAsync(x => x.ElectionId, x => x.Count, cancellationToken);

        var voteCountByElection = await context.Votes
            .AsNoTracking()
            .GroupBy(v => v.ElectionId)
            .Select(g => new { ElectionId = g.Key, Count = g.Count() })
            .ToDictionaryAsync(x => x.ElectionId, x => x.Count, cancellationToken);

        var totalMasterVoters = await context.Voters
            .AsNoTracking()
            .CountAsync(cancellationToken);

        var adminRoleCounts = await context.Admins
            .AsNoTracking()
            .GroupBy(a => a.Role)
            .Select(g => new { Role = g.Key, Count = g.Count() })
            .ToDictionaryAsync(x => x.Role, x => x.Count, cancellationToken);

        var activeSessionCounts = await context.RefreshTokens
            .AsNoTracking()
            .Where(t => t.RevokedAtUtc == null && t.ExpiresAtUtc > utcNow)
            .GroupBy(t => t.AdminId != null)
            .Select(g => new { IsAdmin = g.Key, Count = g.Count() })
            .ToDictionaryAsync(x => x.IsAdmin, x => x.Count, cancellationToken);

        var recentActiveSessions = await context.RefreshTokens
            .AsNoTracking()
            .Where(t => t.RevokedAtUtc == null && t.ExpiresAtUtc > utcNow)
            .OrderByDescending(t => t.CreatedAt)
            .ThenByDescending(t => t.Id)
            .Take(5)
            .Select(t => new RecentActiveSessionResponse(
                t.Id,
                t.AdminId != null ? "Admin" : "Voter",
                t.Admin != null ? t.Admin.Username : (t.Voter != null ? t.Voter.Identifier : string.Empty),
                t.CreatedAt,
                t.ExpiresAtUtc))
            .ToListAsync(cancellationToken);

        var windowStartUtc = GetTrendWindowStartUtc(utcNow);
        var hourlyBuckets = await context.Votes
            .AsNoTracking()
            .Where(v => v.CreatedAt >= windowStartUtc)
            .GroupBy(v => new
            {
                v.CreatedAt.Year,
                v.CreatedAt.Month,
                v.CreatedAt.Day,
                v.CreatedAt.Hour
            })
            .Select(g => new
            {
                g.Key.Year,
                g.Key.Month,
                g.Key.Day,
                g.Key.Hour,
                Count = g.Count()
            })
            .ToListAsync(cancellationToken);

        var hourlyMap = hourlyBuckets.ToDictionary(
            x => new DateTime(x.Year, x.Month, x.Day, x.Hour, 0, 0, DateTimeKind.Utc),
            x => x.Count);

        var activeElectionIds = allElections
            .Where(e => e.Status == ElectionStatus.Active)
            .Select(e => e.Id)
            .ToHashSet();

        var activeElectionDpt = activeElectionIds.Sum(id => voterCountByElection.GetValueOrDefault(id));
        var activeElectionVotes = activeElectionIds.Sum(id => voteCountByElection.GetValueOrDefault(id));
        var totalAllTimeVotes = voteCountByElection.Values.Sum();

        var superAdmins = adminRoleCounts.GetValueOrDefault(AdminRole.SuperAdmin);
        var regularAdmins = adminRoleCounts.GetValueOrDefault(AdminRole.Admin);

        var adminSessions = activeSessionCounts.GetValueOrDefault(true);
        var voterSessions = activeSessionCounts.GetValueOrDefault(false);

        var summary = new SuperAdminOverviewSummaryResponse(
            new ElectionStatusCountResponse(
                allElections.Count,
                activeElectionIds.Count,
                allElections.Count(e => e.Status == ElectionStatus.Draft),
                allElections.Count(e => e.Status == ElectionStatus.Closed)),
            new SuperAdminVoterSummaryResponse(totalMasterVoters, activeElectionDpt),
            new SuperAdminVoteSummaryResponse(
                totalAllTimeVotes,
                activeElectionVotes,
                CalculateTurnout(activeElectionVotes, activeElectionDpt)),
            new SuperAdminAdminSummaryResponse(
                superAdmins + regularAdmins,
                superAdmins,
                regularAdmins),
            new SuperAdminActiveSessionSummaryResponse(
                adminSessions + voterSessions,
                adminSessions,
                voterSessions));

        var trimmedSearch = search?.Trim();
        var filteredElections = allElections
            .Where(e => !status.HasValue || e.Status == status.Value)
            .Where(e => string.IsNullOrWhiteSpace(trimmedSearch) ||
                        e.Title.Contains(trimmedSearch, StringComparison.OrdinalIgnoreCase) ||
                        e.Slug.Contains(trimmedSearch, StringComparison.OrdinalIgnoreCase))
            .OrderBy(e => GetStatusRank(e.Status))
            .ThenByDescending(e => e.CreatedAt)
            .Select(e =>
            {
                var settings = e.PortalSettings ?? new ElectionPortalSettings();
                var adminsCount = adminCountByElection.GetValueOrDefault(e.Id);
                var candidatesCount = candidateCountByElection.GetValueOrDefault(e.Id);
                var votersCount = voterCountByElection.GetValueOrDefault(e.Id);
                var votesCount = voteCountByElection.GetValueOrDefault(e.Id);

                return new SuperAdminOverviewElectionResponse(
                    e.Id,
                    e.Title,
                    e.Slug,
                    e.Status,
                    e.StartAt,
                    e.EndAt,
                    adminsCount,
                    candidatesCount,
                    votersCount,
                    votesCount,
                    CalculateTurnout(votesCount, votersCount),
                    settings.PortalTitle,
                    settings.ThemePreset);
            })
            .ToList();

        var healthAlerts = new List<SuperAdminHealthAlertResponse>();
        var nearStartCutoff = utcNow.AddHours(24);

        foreach (var e in allElections
                     .Where(e => e.Status is ElectionStatus.Draft or ElectionStatus.Active)
                     .OrderBy(e => GetStatusRank(e.Status))
                     .ThenByDescending(e => e.CreatedAt))
        {
            var adminsCount = adminCountByElection.GetValueOrDefault(e.Id);
            var candidatesCount = candidateCountByElection.GetValueOrDefault(e.Id);
            var votersCount = voterCountByElection.GetValueOrDefault(e.Id);
            var logoUrl = e.PortalSettings?.LogoUrl;

            if (adminsCount == 0)
            {
                healthAlerts.Add(new SuperAdminHealthAlertResponse(
                    e.Id,
                    e.Title,
                    e.Slug,
                    "high",
                    "NO_ADMIN",
                    "Election has no assigned admin."));
            }

            if (candidatesCount < 2)
            {
                healthAlerts.Add(new SuperAdminHealthAlertResponse(
                    e.Id,
                    e.Title,
                    e.Slug,
                    "high",
                    "FEW_CANDIDATES",
                    "Election has fewer than 2 candidates."));
            }

            if (votersCount == 0)
            {
                healthAlerts.Add(new SuperAdminHealthAlertResponse(
                    e.Id,
                    e.Title,
                    e.Slug,
                    "high",
                    "EMPTY_VOTERS",
                    "Election has no registered voters (DPT)."));
            }

            if (e.Status == ElectionStatus.Draft && e.StartAt <= nearStartCutoff)
            {
                healthAlerts.Add(new SuperAdminHealthAlertResponse(
                    e.Id,
                    e.Title,
                    e.Slug,
                    "medium",
                    "DRAFT_NEAR_START",
                    "Election is still in Draft status within 24 hours of start time."));
            }

            if (string.IsNullOrWhiteSpace(logoUrl))
            {
                healthAlerts.Add(new SuperAdminHealthAlertResponse(
                    e.Id,
                    e.Title,
                    e.Slug,
                    "low",
                    "MISSING_LOGO",
                    "Portal logo URL is not configured."));
            }
        }

        return new SuperAdminOverviewResponse(
            summary,
            filteredElections,
            healthAlerts,
            BuildHourlyTrend(windowStartUtc, hourlyMap),
            recentActiveSessions);
    }

    private static int GetStatusRank(ElectionStatus status) => status switch
    {
        ElectionStatus.Active => 0,
        ElectionStatus.Draft => 1,
        ElectionStatus.Closed => 2,
        _ => 3
    };

    private static double CalculateTurnout(int votes, int voters) =>
        voters <= 0 ? 0 : Math.Round(votes * 100.0 / voters, 1);

    private static DateTime GetTrendWindowStartUtc(DateTime utcNow) =>
        new DateTime(utcNow.Year, utcNow.Month, utcNow.Day, utcNow.Hour, 0, 0, DateTimeKind.Utc).AddHours(-23);

    private static IReadOnlyCollection<HourlyVoteTrendItemResponse> BuildEmptyHourlyTrend(DateTime utcNow) =>
        BuildHourlyTrend(GetTrendWindowStartUtc(utcNow), new Dictionary<DateTime, int>());

    private static IReadOnlyCollection<HourlyVoteTrendItemResponse> BuildHourlyTrend(
        DateTime windowStartUtc,
        IReadOnlyDictionary<DateTime, int> countsByHour)
    {
        var items = new List<HourlyVoteTrendItemResponse>(24);
        for (var i = 0; i < 24; i++)
        {
            var hour = windowStartUtc.AddHours(i);
            items.Add(new HourlyVoteTrendItemResponse(hour, countsByHour.GetValueOrDefault(hour)));
        }

        return items;
    }
}
