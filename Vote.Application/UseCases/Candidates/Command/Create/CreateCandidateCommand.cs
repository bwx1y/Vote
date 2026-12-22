using MapsterMapper;
using MediatR;
using Vote.Application.Abstraction.Common.Exceptions;
using Vote.Application.Abstraction.Persistence.Repository;
using Vote.Application.UseCases.Candidates.Common;
using Vote.Domain.Entities;

namespace Vote.Application.UseCases.Candidates.Command.Create;

public sealed record CreateCandidateCommand(
    Guid ElectionId,
    Guid AdminId,
    bool IsSuperAdmin,
    int OrderNumber,
    string Name,
    string PictureUrl,
    string Description) : IRequest<CandidateResponse>;

public sealed class CreateCandidateHandler(
    IElectionRepository elections,
    IElectionAdminRepository electionAdmins,
    ICandidateRepository candidates,
    IMapper mapper) : IRequestHandler<CreateCandidateCommand, CandidateResponse>
{
    public async Task<CandidateResponse> Handle(
        CreateCandidateCommand request,
        CancellationToken cancellationToken)
    {
        var election = await elections.FindById(request.ElectionId);
        if (!request.IsSuperAdmin &&
            await electionAdmins.FindAsync(request.ElectionId, request.AdminId, cancellationToken) is null)
            throw new ForbiddenAccessException("You are not assigned to this election.");

        if (request.OrderNumber <= 0)
            throw new ArgumentException("orderNumber must be greater than 0.");

        var name = RequireText(request.Name, "name", 100);
        var pictureUrl = RequireText(request.PictureUrl, "pictureUrl", 100);
        var description = request.Description?.Trim() ?? string.Empty;

        var candidate = Candidate.Create(request.OrderNumber, name, pictureUrl, description, election);

        if (!await candidates.TryAddAsync(candidate, cancellationToken))
            throw new CandidateConflictException("Candidate name is already in use.");

        return mapper.Map<CandidateResponse>(candidate);
    }

    private static string RequireText(string? value, string field, int maxLength)
    {
        var trimmed = value?.Trim();
        if (string.IsNullOrWhiteSpace(trimmed) || trimmed.Length > maxLength)
            throw new ArgumentException($"{field} must contain 1 to {maxLength} characters.");

        return trimmed;
    }
}
