using MapsterMapper;
using MediatR;
using Vote.Application.Abstraction.Persistence.Repository;
using Vote.Application.UseCases.User.Command;

namespace Vote.Application.UseCases.User.Query.GetById;

public sealed record GetUserByIdQuery(Guid Id) : IRequest<UserResponse>;

public sealed class GetUserByIdHandler(IAdminRepository admins, IMapper mapper)
    : IRequestHandler<GetUserByIdQuery, UserResponse>
{
    public async Task<UserResponse> Handle(GetUserByIdQuery request, CancellationToken cancellationToken)
    {
        var admin = await admins.FindByIdAsync(request.Id, cancellationToken)
                    ?? throw new KeyNotFoundException("User not found.");

        return mapper.Map<UserResponse>(admin);
    }
}
