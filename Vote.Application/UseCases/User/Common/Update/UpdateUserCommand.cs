using MapsterMapper;
using MediatR;
using Vote.Application.Abstraction.Persistence.Repository;
using Vote.Application.Abstraction.Security;
using Vote.Application.UseCases.User.Command;
using Vote.Domain.Enums;

namespace Vote.Application.UseCases.User.Common.Update;

public sealed record UpdateUserCommand(Guid Id, string? Username, string? Password, AdminRole? Role)
    : IRequest<UserResponse>;

public sealed class UpdateUserHandler(
    IAdminRepository admins,
    IPasswordHasher hasher,
    IMapper mapper)
    : IRequestHandler<UpdateUserCommand, UserResponse>
{
    public async Task<UserResponse> Handle(UpdateUserCommand request, CancellationToken cancellationToken)
    {
        var admin = await admins.FindByIdAsync(request.Id, cancellationToken)
                    ?? throw new KeyNotFoundException("User not found.");

        var changed = false;

        if (request.Username is not null)
        {
            admin.Rename(RequireUsername(request.Username));
            changed = true;
        }

        if (request.Password is not null)
        {
            admin.ChangePassword(hasher.Hash(RequirePassword(request.Password)));
            changed = true;
        }

        if (request.Role is not null)
        {
            admin.ChangeRole(request.Role.Value);
            changed = true;
        }

        if (!changed)
            throw new ArgumentException("Provide at least one of username, password, or role.");

        if (!await admins.TryUpdateAsync(admin, cancellationToken))
            throw new UserConflictException("Username is already in use.");

        return mapper.Map<UserResponse>(admin);
    }

    private static string RequireUsername(string? value)
    {
        var username = value?.Trim();
        if (string.IsNullOrWhiteSpace(username) || username.Length > 150)
            throw new ArgumentException("username must contain 1 to 150 characters.");

        return username;
    }

    private static string RequirePassword(string? value)
    {
        if (string.IsNullOrWhiteSpace(value) || value.Length is < 8 or > 72)
            throw new ArgumentException("password must contain 8 to 72 characters.");

        return value;
    }
}
