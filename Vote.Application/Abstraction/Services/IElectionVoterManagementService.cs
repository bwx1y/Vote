using Vote.Application.UseCases.ElectionVoters.Common;
using Vote.Application.UseCases.Voters.Common;

namespace Vote.Application.Abstraction.Services;

public interface IElectionVoterManagementService
{
    Task<ElectionVoterPage> GetVotersAsync(
        Guid electionId,
        int page,
        int pageSize,
        string? search,
        string? groupLabel,
        Guid adminId,
        bool isSuperAdmin,
        CancellationToken cancellationToken);

    Task<ElectionVoterAssignmentResult> AddAsync(
        Guid electionId,
        IReadOnlyCollection<Guid> voterIds,
        Guid adminId,
        bool isSuperAdmin,
        CancellationToken cancellationToken);

    Task<ElectionVoterAssignmentResult> AssignGroupAsync(
        Guid electionId,
        string? groupLabel,
        Guid adminId,
        bool isSuperAdmin,
        CancellationToken cancellationToken);

    Task<ElectionVoterImportResult> ImportAsync(
        Guid electionId,
        IReadOnlyCollection<VoterImportRow> rows,
        Guid adminId,
        bool isSuperAdmin,
        CancellationToken cancellationToken);

    Task RemoveAsync(Guid electionId, Guid voterId, Guid adminId, bool isSuperAdmin, CancellationToken cancellationToken);
}
