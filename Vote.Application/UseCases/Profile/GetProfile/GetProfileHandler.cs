using MediatR;
using Vote.Application.Abstraction.Persistence.Repository;
using Vote.Application.UseCases.Profile.Common;

namespace Vote.Application.UseCases.Profile.GetProfile;

public sealed class GetProfileHandler(IAdminRepository admins, IVoterRepository voters)
    : IRequestHandler<GetProfileCommand, ProfileResponse>
{
    public async Task<ProfileResponse> Handle(GetProfileCommand request, CancellationToken cancellationToken)
    {
        if (request.IsAdmin)
        {
            var admin = await admins.FindByIdAsync(request.AccountId, cancellationToken)
                        ?? throw new UnauthorizedAccessException("Account not found.");
            return ProfileResponse.From(admin);
        }

        var voter = await voters.FindByIdAsync(request.AccountId, cancellationToken)
                    ?? throw new UnauthorizedAccessException("Account not found.");
        return ProfileResponse.From(voter);
    }
}