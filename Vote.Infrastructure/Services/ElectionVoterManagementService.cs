using Microsoft.EntityFrameworkCore;
using Vote.Application.Abstraction.Services;
using Vote.Application.UseCases.ElectionVoters.Common;
using Vote.Application.UseCases.Voters.Common;
using Vote.Domain.Entities;
using Vote.Infrastructure.Persistence;

namespace Vote.Infrastructure.Services;

public sealed class ElectionVoterManagementService(
    ApplicationDbContext context,
    IElectionAccessService electionAccess,
    Vote.Application.Abstraction.Security.IPasswordHasher passwordHasher)
    : IElectionVoterManagementService
{
    public async Task<ElectionVoterPage> GetVotersAsync(
        Guid electionId,
        int page,
        int pageSize,
        string? search,
        string? groupLabel,
        Guid adminId,
        bool isSuperAdmin,
        CancellationToken cancellationToken)
    {
        await electionAccess.EnsureCanManageAsync(electionId, adminId, isSuperAdmin, cancellationToken);

        page = Math.Max(1, page);
        pageSize = Math.Clamp(pageSize, 1, 100);
        var searchTerm = search?.Trim();
        var group = groupLabel?.Trim();
        var query = context.ElectionVoters
            .AsNoTracking()
            .Where(link => link.ElectionId == electionId);

        if (!string.IsNullOrWhiteSpace(searchTerm))
            query = query.Where(link => link.Voter.Identifier.Contains(searchTerm) || link.Voter.FullName.Contains(searchTerm));

        if (!string.IsNullOrWhiteSpace(group))
            query = query.Where(link => link.Voter.GroupLabel == group);

        var totalCount = await query.CountAsync(cancellationToken);
        var skip = (int)Math.Min((long)(page - 1) * pageSize, int.MaxValue);
        var items = await query
            .OrderBy(link => link.Voter.FullName)
            .ThenBy(link => link.VoterId)
            .Skip(skip)
            .Take(pageSize)
            .Select(link => new ElectionVoterListItem(
                link.Id,
                link.VoterId,
                link.Voter.Identifier,
                link.Voter.FullName,
                link.Voter.GroupLabel,
                link.CreatedAt))
            .ToListAsync(cancellationToken);

        return new ElectionVoterPage(items, totalCount, page, pageSize);
    }

    public async Task<ElectionVoterAssignmentResult> AddAsync(
        Guid electionId,
        IReadOnlyCollection<Guid> voterIds,
        Guid adminId,
        bool isSuperAdmin,
        CancellationToken cancellationToken)
    {
        await electionAccess.EnsureCanManageAsync(electionId, adminId, isSuperAdmin, cancellationToken);

        var requestedIds = voterIds.Distinct().ToArray();
        var activeVoterIds = requestedIds.Length == 0
            ? new List<Guid>()
            : await context.Voters.AsNoTracking()
                .Where(voter => requestedIds.Contains(voter.Id))
                .Select(voter => voter.Id)
                .ToListAsync(cancellationToken);
        var existingIds = activeVoterIds.Count == 0
            ? new HashSet<Guid>()
            : (await context.ElectionVoters.AsNoTracking()
                .Where(link => link.ElectionId == electionId && activeVoterIds.Contains(link.VoterId))
                .Select(link => link.VoterId)
                .ToListAsync(cancellationToken))
                .ToHashSet();
        var idsToAdd = activeVoterIds.Where(id => !existingIds.Contains(id)).ToArray();

        if (idsToAdd.Length > 0)
        {
            context.ElectionVoters.AddRange(idsToAdd.Select(id => ElectionVoter.Create(electionId, id)));
            await context.SaveChangesAsync(cancellationToken);
        }

        return new ElectionVoterAssignmentResult(idsToAdd.Length, voterIds.Count - idsToAdd.Length);
    }

    public async Task<ElectionVoterAssignmentResult> AssignGroupAsync(
        Guid electionId,
        string? groupLabel,
        Guid adminId,
        bool isSuperAdmin,
        CancellationToken cancellationToken)
    {
        await electionAccess.EnsureCanManageAsync(electionId, adminId, isSuperAdmin, cancellationToken);
        var group = groupLabel?.Trim();
        if (string.IsNullOrWhiteSpace(group) || group.Length > 150)
            throw new ArgumentException("groupLabel must contain 1 to 150 characters.");

        var voterIds = await context.Voters.AsNoTracking()
            .Where(voter => voter.GroupLabel == group)
            .Select(voter => voter.Id)
            .ToListAsync(cancellationToken);
        var existingIds = voterIds.Count == 0
            ? new HashSet<Guid>()
            : (await context.ElectionVoters.AsNoTracking()
                .Where(link => link.ElectionId == electionId && voterIds.Contains(link.VoterId))
                .Select(link => link.VoterId)
                .ToListAsync(cancellationToken))
                .ToHashSet();
        var idsToAdd = voterIds.Where(id => !existingIds.Contains(id)).ToArray();

        if (idsToAdd.Length > 0)
        {
            context.ElectionVoters.AddRange(idsToAdd.Select(id => ElectionVoter.Create(electionId, id)));
            await context.SaveChangesAsync(cancellationToken);
        }

        return new ElectionVoterAssignmentResult(idsToAdd.Length, voterIds.Count - idsToAdd.Length);
    }

    public async Task<ElectionVoterImportResult> ImportAsync(
        Guid electionId,
        IReadOnlyCollection<VoterImportRow> rows,
        Guid adminId,
        bool isSuperAdmin,
        CancellationToken cancellationToken)
    {
        await electionAccess.EnsureCanManageAsync(electionId, adminId, isSuperAdmin, cancellationToken);
        var errors = new List<VoterImportError>();
        var validRows = new List<(VoterImportRow Row, string Identifier)>();

        foreach (var row in rows)
        {
            if (row.ParseError is not null)
            {
                errors.Add(Error(row, row.ParseError));
                continue;
            }

            try
            {
                validRows.Add((row, RequireText(row.Identifier, "identifier")));
            }
            catch (ArgumentException exception)
            {
                errors.Add(Error(row, exception.Message));
            }
        }

        await using var transaction = await context.Database.BeginTransactionAsync(cancellationToken);
        var identifiers = validRows.Select(row => row.Identifier).Distinct(StringComparer.OrdinalIgnoreCase).ToArray();
        var existingVoters = identifiers.Length == 0
            ? new Dictionary<string, Guid>(StringComparer.OrdinalIgnoreCase)
            : (await context.Voters.AsNoTracking()
                .Where(voter => identifiers.Contains(voter.Identifier))
                .Select(voter => new { voter.Id, voter.Identifier })
                .ToListAsync(cancellationToken))
                .ToDictionary(voter => voter.Identifier, voter => voter.Id, StringComparer.OrdinalIgnoreCase);
        var registeredIds = (await context.ElectionVoters.AsNoTracking()
            .Where(link => link.ElectionId == electionId)
            .Select(link => link.VoterId)
            .ToListAsync(cancellationToken))
            .ToHashSet();
        var seenIdentifiers = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        var newVotersCreated = 0;
        var assignedToElection = 0;

        foreach (var (row, identifier) in validRows)
        {
            var isExisting = existingVoters.TryGetValue(identifier, out var voterId);
            Voter? newVoter = null;
            if (!isExisting)
            {
                try
                {
                    var fullName = RequireText(row.FullName, "full_name");
                    var groupLabel = RequireText(row.GroupLabel, "group_label");
                    var password = RequirePassword(row.Password);
                    newVoter = Voter.Create(identifier, fullName, passwordHasher.Hash(password), groupLabel);
                    voterId = newVoter.Id;
                }
                catch (ArgumentException exception)
                {
                    errors.Add(Error(row, exception.Message));
                    continue;
                }
            }

            if (!seenIdentifiers.Add(identifier))
            {
                errors.Add(Error(row, "identifier is duplicated in the CSV."));
                continue;
            }

            if (registeredIds.Contains(voterId))
            {
                errors.Add(Error(row, "voter is already registered in this election."));
                continue;
            }

            if (newVoter is not null)
            {
                context.Voters.Add(newVoter);
                newVotersCreated++;
                existingVoters.Add(identifier, voterId);
            }

            context.ElectionVoters.Add(ElectionVoter.Create(electionId, voterId));
            registeredIds.Add(voterId);
            assignedToElection++;
        }

        if (assignedToElection > 0)
            await context.SaveChangesAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);

        return new ElectionVoterImportResult(
            rows.Count,
            newVotersCreated,
            assignedToElection,
            rows.Count - assignedToElection,
            errors);
    }

    public async Task RemoveAsync(
        Guid electionId,
        Guid voterId,
        Guid adminId,
        bool isSuperAdmin,
        CancellationToken cancellationToken)
    {
        await electionAccess.EnsureCanManageAsync(electionId, adminId, isSuperAdmin, cancellationToken);
        var link = await context.ElectionVoters.SingleOrDefaultAsync(
                       item => item.ElectionId == electionId && item.VoterId == voterId,
                       cancellationToken)
                   ?? throw new KeyNotFoundException("Voter is not registered in this election.");

        context.ElectionVoters.Remove(link);
        await context.SaveChangesAsync(cancellationToken);
    }

    private static string RequireText(string? value, string fieldName)
    {
        var normalized = value?.Trim();
        if (string.IsNullOrWhiteSpace(normalized) || normalized.Length > 150)
            throw new ArgumentException($"{fieldName} must contain 1 to 150 characters.");

        return normalized;
    }

    private static string RequirePassword(string? value)
    {
        if (string.IsNullOrWhiteSpace(value) || value.Length is < 8 or > 72)
            throw new ArgumentException("password must contain 8 to 72 characters.");

        return value;
    }

    private static VoterImportError Error(VoterImportRow row, string reason) =>
        new(row.RowNumber, row.Identifier?.Trim() ?? string.Empty, reason);
}
