using MediatR;
using Vote.Application.Abstraction.Persistence;
using Vote.Application.Abstraction.Persistence.Repository;
using Vote.Application.UseCases.Profile.Common;

namespace Vote.Application.UseCases.Profile.UpdateProfile;

public sealed class UpdateProfileHandler(IAdminRepository admins, IVoterRepository voters, IUnitOfWork unitOfWork)
    : IRequestHandler<ProfileCommand, ProfileResponse>
{
    public async Task<ProfileResponse> Handle(ProfileCommand request, CancellationToken cancellationToken)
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

            return ProfileResponse.From(admin);
        }

        if (request.Username is not null)
            throw new ArgumentException("A voter can only change fullName.");

        var fullName = RequireName(request.FullName, "fullName");
        var voter = await voters.FindByIdAsync(request.AccountId, cancellationToken)
                    ?? throw new UnauthorizedAccessException("Account not found.");
        voter.ChangeFullName(fullName);
        await unitOfWork.SaveChangesAsync(cancellationToken);
        return ProfileResponse.From(voter);
    }

    private static string RequireName(string? value, string field)
    {
        var name = value?.Trim();
        if (name is null || name.Length is 0 or > 150)
            throw new ArgumentException($"{field} must contain 1 to 150 characters.");

        return name;
    }
}

public sealed class ProfileConflictException(string message) : Exception(message);
