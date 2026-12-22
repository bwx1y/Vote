using MediatR;
using Vote.Application.Abstraction.Common.Exceptions;
using Vote.Application.Abstraction.Persistence.Repository;
using Vote.Application.UseCases.Voters.Common;

namespace Vote.Application.UseCases.Voters.Query.Get;

public sealed record GetVotersQuery(
    int Page,
    int Limit,
    Guid? ElectionId,
    bool? HasVoted,
    string? Search,
    string? GroupLabel,
    Guid AdminId,
    bool IsSuperAdmin)
    : IRequest<(ICollection<VoterResponse> Items, bool HasNextPage, int Page, int PageSize)>;

public sealed class GetVotersHandler(
    IVoterRepository voters,
    IElectionRepository elections,
    IElectionAdminRepository electionAdmins)
    : IRequestHandler<GetVotersQuery, (ICollection<VoterResponse> Items, bool HasNextPage, int Page, int PageSize)>
{
    public async Task<(ICollection<VoterResponse> Items, bool HasNextPage, int Page, int PageSize)> Handle(
        GetVotersQuery request,
        CancellationToken cancellationToken)
    {
        if (request.HasVoted.HasValue && !request.ElectionId.HasValue)
            throw new ArgumentException("electionId is required when filtering by hasVoted.");

        if (request.ElectionId.HasValue)
        {
            var election = await elections.FindByIdAsync(request.ElectionId.Value, cancellationToken);
            if (election is null)
                throw new KeyNotFoundException("Election not found.");

            if (!request.IsSuperAdmin &&
                await electionAdmins.FindAsync(request.ElectionId.Value, request.AdminId, cancellationToken) is null)
            {
                throw new ForbiddenAccessException("You are not assigned to this election.");
            }
        }

        var page = Math.Max(1, request.Page);
        var size = Math.Clamp(request.Limit, 1, 100);

        var result = await voters.FindAllAsync(
            page,
            size,
            request.ElectionId,
            request.HasVoted,
            request.Search,
            request.GroupLabel,
            request.IsSuperAdmin ? null : request.AdminId,
            cancellationToken);

        return (result.Items, result.HasNextPage, page, size);
    }
}
