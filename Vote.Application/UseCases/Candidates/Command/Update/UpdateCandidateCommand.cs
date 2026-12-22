using MapsterMapper;
using MediatR;
using Vote.Application.Abstraction.Common.Exceptions;
using Vote.Application.Abstraction.Persistence.Repository;
using Vote.Application.UseCases.Candidates.Common;

namespace Vote.Application.UseCases.Candidates.Command.Update;

public sealed record UpdateCandidateCommand(
    Guid ElectionId,
    Guid AdminId,
    bool IsSuperAdmin,
    Guid Id,
    int? OrderNumber,
    string? Name,
    string? PictureUrl,
    string? Description) : IRequest<CandidateResponse>;

public sealed class UpdateCandidateHandler(
    IElectionRepository elections,
    IElectionAdminRepository electionAdmins,
    ICandidateRepository candidates,
    IMapper mapper) : IRequestHandler<UpdateCandidateCommand, CandidateResponse>
{
    public async Task<CandidateResponse> Handle(
        UpdateCandidateCommand request,
        CancellationToken cancellationToken)
    {
        await elections.FindById(request.ElectionId);
        if (!request.IsSuperAdmin &&
            await electionAdmins.FindAsync(request.ElectionId, request.AdminId, cancellationToken) is null)
            throw new ForbiddenAccessException("You are not assigned to this election.");

        var candidate = await candidates.FindByIdAsync(request.ElectionId, request.Id, cancellationToken)
                        ?? throw new KeyNotFoundException("Candidate not found.");

        if (request.OrderNumber is null &&
            request.Name is null &&
            request.PictureUrl is null &&
            request.Description is null)
        {
            throw new ArgumentException("Provide at least one of orderNumber, name, pictureUrl, or description.");
        }

        var orderNumber = request.OrderNumber ?? candidate.OrderNumber;
        if (orderNumber <= 0)
            throw new ArgumentException("orderNumber must be greater than 0.");

        var name = request.Name is not null ? RequireText(request.Name, "name", 100) : candidate.Name;
        var pictureUrl = request.PictureUrl is not null ? RequireText(request.PictureUrl, "pictureUrl", 100) : candidate.PictureUrl;
        var description = request.Description is not null ? request.Description.Trim() : candidate.Description;

        candidate.Update(orderNumber, name, pictureUrl, description);

        if (!await candidates.TryUpdateAsync(candidate, cancellationToken))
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
