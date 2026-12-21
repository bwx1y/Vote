using MediatR;
using Vote.Application.Abstraction.Persistence.Repository;

namespace Vote.Application.UseCases.User.Common.Delete;

public sealed record DeleteUserCommand(Guid Id) : IRequest;

public sealed class DeleteUserHandler(IAdminRepository admins) : IRequestHandler<DeleteUserCommand>
{
    public async Task Handle(DeleteUserCommand request, CancellationToken cancellationToken)
    {
        var admin = await admins.FindByIdAsync(request.Id, cancellationToken)
                    ?? throw new KeyNotFoundException("User not found.");

        await admins.DeleteAsync(admin, cancellationToken);
    }
}
