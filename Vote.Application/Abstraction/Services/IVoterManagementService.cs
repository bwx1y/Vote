using Vote.Application.UseCases.Voters.Common;

namespace Vote.Application.Abstraction.Services;

public interface IVoterManagementService
{
    Task<VoterPage> GetVotersAsync(
        int page,
        int pageSize,
        string? search,
        string? groupLabel,
        Guid? excludeElectionId,
        CancellationToken cancellationToken);

    Task<IReadOnlyCollection<VoterGroupCount>> GetGroupsAsync(CancellationToken cancellationToken);
    Task<VoterDetailsResponse> GetByIdAsync(Guid id, CancellationToken cancellationToken);
    Task<VoterListItem> CreateAsync(string? identifier, string? fullName, string? groupLabel, string? password, CancellationToken cancellationToken);
    Task UpdateAsync(Guid id, string? identifier, string? fullName, string? groupLabel, CancellationToken cancellationToken);
    Task ResetPasswordAsync(Guid id, string? newPassword, CancellationToken cancellationToken);
    Task DeleteAsync(Guid id, CancellationToken cancellationToken);
    Task<VoterImportResult> ImportAsync(IReadOnlyCollection<VoterImportRow> rows, CancellationToken cancellationToken);
}
