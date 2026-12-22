using Microsoft.EntityFrameworkCore;
using MySqlConnector;
using Vote.Application.Abstraction.Security;
using Vote.Application.Abstraction.Services;
using Vote.Application.UseCases.Voters.Common;
using Vote.Domain.Entities;
using Vote.Infrastructure.Persistence;

namespace Vote.Infrastructure.Services;

public sealed class VoterManagementService(ApplicationDbContext context, IPasswordHasher passwordHasher)
    : IVoterManagementService
{
    public async Task<VoterPage> GetVotersAsync(
        int page,
        int pageSize,
        string? search,
        string? groupLabel,
        Guid? excludeElectionId,
        CancellationToken cancellationToken)
    {
        page = Math.Max(1, page);
        pageSize = Math.Clamp(pageSize, 1, 100);
        var searchTerm = search?.Trim();
        var group = groupLabel?.Trim();
        var query = context.Voters.AsNoTracking();

        if (!string.IsNullOrWhiteSpace(searchTerm))
            query = query.Where(voter => voter.Identifier.Contains(searchTerm) || voter.FullName.Contains(searchTerm));

        if (!string.IsNullOrWhiteSpace(group))
            query = query.Where(voter => voter.GroupLabel == group);

        if (excludeElectionId.HasValue)
            query = query.Where(voter => !context.ElectionVoters.Any(link =>
                link.ElectionId == excludeElectionId.Value && link.VoterId == voter.Id));

        var totalCount = await query.CountAsync(cancellationToken);
        var skip = (int)Math.Min((long)(page - 1) * pageSize, int.MaxValue);
        var items = await query
            .OrderBy(voter => voter.FullName)
            .ThenBy(voter => voter.Id)
            .Skip(skip)
            .Take(pageSize)
            .Select(voter => new VoterListItem(
                voter.Id,
                voter.Identifier,
                voter.FullName,
                voter.GroupLabel,
                context.ElectionVoters.Count(link => link.VoterId == voter.Id),
                voter.CreatedAt))
            .ToListAsync(cancellationToken);

        return new VoterPage(items, totalCount, page, pageSize);
    }

    public async Task<IReadOnlyCollection<VoterGroupCount>> GetGroupsAsync(CancellationToken cancellationToken) =>
        await context.Voters
            .AsNoTracking()
            .GroupBy(voter => voter.GroupLabel)
            .Select(group => new VoterGroupCount(group.Key, group.Count()))
            .OrderBy(group => group.GroupLabel)
            .ToListAsync(cancellationToken);

    public async Task<VoterDetailsResponse> GetByIdAsync(Guid id, CancellationToken cancellationToken)
    {
        var voter = await context.Voters.AsNoTracking()
            .Where(item => item.Id == id)
            .Select(item => new
            {
                item.Id,
                item.Identifier,
                item.FullName,
                item.GroupLabel,
                item.CreatedAt
            })
            .SingleOrDefaultAsync(cancellationToken)
            ?? throw new KeyNotFoundException("Voter not found.");

        var elections = await context.ElectionVoters.AsNoTracking()
            .Where(link => link.VoterId == id)
            .OrderBy(link => link.Election.Title)
            .ThenBy(link => link.ElectionId)
            .Select(link => new VoterElectionParticipation(
                link.ElectionId,
                link.Election.Title,
                link.Election.Slug,
                link.Election.Status,
                link.HasVoted,
                link.VotedAt))
            .ToListAsync(cancellationToken);

        return new VoterDetailsResponse(
            voter.Id, voter.Identifier, voter.FullName, voter.GroupLabel, voter.CreatedAt, elections);
    }

    public async Task<VoterListItem> CreateAsync(
        string? identifier,
        string? fullName,
        string? groupLabel,
        string? password,
        CancellationToken cancellationToken)
    {
        var normalizedIdentifier = RequireText(identifier, "identifier");
        var name = RequireText(fullName, "fullName");
        var group = RequireText(groupLabel, "groupLabel");
        var rawPassword = RequirePassword(password);

        if (await context.Voters.AsNoTracking().AnyAsync(voter => voter.Identifier == normalizedIdentifier, cancellationToken))
            throw new VoterConflictException("identifier is already in use.");

        var voter = Voter.Create(normalizedIdentifier, name, passwordHasher.Hash(rawPassword), group);
        context.Voters.Add(voter);
        await SaveVoterAsync("identifier is already in use.", cancellationToken);

        return new VoterListItem(voter.Id, voter.Identifier, voter.FullName, voter.GroupLabel, 0, voter.CreatedAt);
    }

    public async Task UpdateAsync(
        Guid id,
        string? identifier,
        string? fullName,
        string? groupLabel,
        CancellationToken cancellationToken)
    {
        var voter = await context.Voters.SingleOrDefaultAsync(item => item.Id == id, cancellationToken)
                    ?? throw new KeyNotFoundException("Voter not found.");
        var normalizedIdentifier = RequireText(identifier, "identifier");
        var name = RequireText(fullName, "fullName");
        var group = RequireText(groupLabel, "groupLabel");

        if (!string.Equals(voter.Identifier, normalizedIdentifier, StringComparison.Ordinal) &&
            await context.Voters.AsNoTracking().AnyAsync(
                item => item.Id != id && item.Identifier == normalizedIdentifier,
                cancellationToken))
        {
            throw new VoterConflictException("identifier is already in use.");
        }

        voter.Update(normalizedIdentifier, name, group);
        await SaveVoterAsync("identifier is already in use.", cancellationToken);
    }

    public async Task ResetPasswordAsync(Guid id, string? newPassword, CancellationToken cancellationToken)
    {
        var voter = await context.Voters.SingleOrDefaultAsync(item => item.Id == id, cancellationToken)
                    ?? throw new KeyNotFoundException("Voter not found.");
        voter.ChangePassword(passwordHasher.Hash(RequirePassword(newPassword)));

        var now = DateTime.UtcNow;
        var activeTokens = await context.RefreshTokens
            .Where(token => token.VoterId == id && token.RevokedAtUtc == null && token.ExpiresAtUtc > now)
            .ToListAsync(cancellationToken);
        foreach (var token in activeTokens)
            token.Revoke(now);

        await context.SaveChangesAsync(cancellationToken);
    }

    public async Task DeleteAsync(Guid id, CancellationToken cancellationToken)
    {
        var voter = await context.Voters.SingleOrDefaultAsync(item => item.Id == id, cancellationToken)
                    ?? throw new KeyNotFoundException("Voter not found.");

        var now = DateTime.UtcNow;
        var activeTokens = await context.RefreshTokens
            .Where(token => token.VoterId == id && token.RevokedAtUtc == null && token.ExpiresAtUtc > now)
            .ToListAsync(cancellationToken);
        foreach (var token in activeTokens)
            token.Revoke(now);

        context.Remove(voter);
        await context.SaveChangesAsync(cancellationToken);
    }

    public async Task<VoterImportResult> ImportAsync(
        IReadOnlyCollection<VoterImportRow> rows,
        CancellationToken cancellationToken)
    {
        var errors = new List<VoterImportError>();
        var candidates = new List<(VoterImportRow Row, string Identifier, string FullName, string GroupLabel, string Password)>();
        var seenIdentifiers = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

        foreach (var row in rows)
        {
            if (row.ParseError is not null)
            {
                errors.Add(Error(row, row.ParseError));
                continue;
            }

            try
            {
                var identifier = RequireText(row.Identifier, "identifier");
                var fullName = RequireText(row.FullName, "full_name");
                var groupLabel = RequireText(row.GroupLabel, "group_label");
                var password = RequirePassword(row.Password);

                if (!seenIdentifiers.Add(identifier))
                {
                    errors.Add(Error(row, "identifier is duplicated in the CSV."));
                    continue;
                }

                candidates.Add((row, identifier, fullName, groupLabel, password));
            }
            catch (ArgumentException exception)
            {
                errors.Add(Error(row, exception.Message));
            }
        }

        var identifiers = candidates.Select(candidate => candidate.Identifier).Distinct(StringComparer.OrdinalIgnoreCase).ToArray();
        var existingIdentifiers = identifiers.Length == 0
            ? new HashSet<string>(StringComparer.OrdinalIgnoreCase)
            : (await context.Voters.AsNoTracking()
                .Where(voter => identifiers.Contains(voter.Identifier))
                .Select(voter => voter.Identifier)
                .ToListAsync(cancellationToken))
                .ToHashSet(StringComparer.OrdinalIgnoreCase);

        var newVoters = new List<Voter>();
        foreach (var candidate in candidates)
        {
            if (existingIdentifiers.Contains(candidate.Identifier))
            {
                errors.Add(Error(candidate.Row, "identifier already exists."));
                continue;
            }

            newVoters.Add(Voter.Create(
                candidate.Identifier,
                candidate.FullName,
                passwordHasher.Hash(candidate.Password),
                candidate.GroupLabel));
        }

        if (newVoters.Count > 0)
        {
            await using var transaction = await context.Database.BeginTransactionAsync(cancellationToken);
            context.Voters.AddRange(newVoters);
            await SaveVoterAsync("An identifier in the CSV is already in use.", cancellationToken);
            await transaction.CommitAsync(cancellationToken);
        }

        return new VoterImportResult(rows.Count, newVoters.Count, rows.Count - newVoters.Count, errors);
    }

    private async Task SaveVoterAsync(string conflictMessage, CancellationToken cancellationToken)
    {
        try
        {
            await context.SaveChangesAsync(cancellationToken);
        }
        catch (DbUpdateException exception) when (exception.InnerException is MySqlException { ErrorCode: MySqlErrorCode.DuplicateKeyEntry })
        {
            throw new VoterConflictException(conflictMessage);
        }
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
