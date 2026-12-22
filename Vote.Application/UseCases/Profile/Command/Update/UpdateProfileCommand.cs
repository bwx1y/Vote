using MapsterMapper;
using MediatR;
using Vote.Application.Abstraction.Persistence;
using Vote.Application.Abstraction.Persistence.Repository;
using Vote.Application.UseCases.Profile.Common;

namespace Vote.Application.UseCases.Profile.Command.Update;

public sealed record UpdateProfileCommand(Guid AccountId, bool IsAdmin, string? Username, string? FullName)
    : IRequest<ProfileResponse>;

public sealed class UpdateProfileHandler(
    IAdminRepository admins,
    IVoterRepository voters,
    IUnitOfWork unitOfWork,
    IMapper mapper)
    : IRequestHandler<UpdateProfileCommand, ProfileResponse>
{
    public async Task<ProfileResponse> Handle(UpdateProfileCommand request, CancellationToken cancellationToken)
    {
        if (request.IsAdmin)
        {
            if (request.FullName is not null)
                throw new ArgumentException("An admin can only change username.");

            var username = RequireName(request.Username, "username");
            var admin = await admins.FindByIdAsync(request.AccountId, cancellationToken)
                        ?? throw new UnauthorizedAccessException("Account not found.");
            if (!await admins.TryRenameAsync(admin, username, cancellationToken))
                throw new ProfileConflictException("Username is already in use.");

            return mapper.Map<ProfileResponse>(admin);
        }

        if (request.Username is not null)
            throw new ArgumentException("A voter can only change fullName.");

        var fullName = RequireName(request.FullName, "fullName");
        var voter = await voters.FindByIdAsync(request.AccountId, cancellationToken)
                    ?? throw new UnauthorizedAccessException("Account not found.");
        voter.ChangeFullName(fullName);
        await unitOfWork.SaveChangesAsync(cancellationToken);
        return mapper.Map<ProfileResponse>(voter);
    }

    private static string RequireName(string? value, string field)
    {
        var name = value?.Trim();
        if (name is null || name.Length is 0 or > 150)
            throw new ArgumentException($"{field} must contain 1 to 150 characters.");

        return name;
    }
}
