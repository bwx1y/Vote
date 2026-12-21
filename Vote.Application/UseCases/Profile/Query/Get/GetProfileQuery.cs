using MediatR;
using MapsterMapper;
using Vote.Application.Abstraction.Persistence.Repository;
using Vote.Application.UseCases.Profile.Common;

namespace Vote.Application.UseCases.Profile.Query.Get;

public sealed record GetProfileQuery(Guid AccountId, bool IsAdmin) : IRequest<ProfileResponse>;

public sealed class GetProfileQueryHandler(IAdminRepository admins, IVoterRepository voters, IMapper mapper)
    : IRequestHandler<GetProfileQuery, ProfileResponse>
{
    public async Task<ProfileResponse> Handle(GetProfileQuery request, CancellationToken cancellationToken)
    {
        if (request.IsAdmin)
        {
            var admin = await admins.FindByIdAsync(request.AccountId, cancellationToken)
                        ?? throw new UnauthorizedAccessException("Account not found.");
            return mapper.Map<ProfileResponse>(admin);
        }

        var voter = await voters.FindByIdAsync(request.AccountId, cancellationToken)
                    ?? throw new UnauthorizedAccessException("Account not found.");
        return mapper.Map<ProfileResponse>(voter);
    }
}
