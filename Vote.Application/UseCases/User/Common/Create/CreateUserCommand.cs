using MapsterMapper;
using MediatR;
using Vote.Application.Abstraction.Persistence.Repository;
using Vote.Application.Abstraction.Security;
using Vote.Application.UseCases.User.Command;
using Vote.Domain.Entities;
using Vote.Domain.Enums;

namespace Vote.Application.UseCases.User.Common.Create;

public sealed record CreateUserCommand(string Username, string Password, AdminRole Role) : IRequest<UserResponse>;

public sealed class CreateUserHandler(IAdminRepository admins, IPasswordHasher hasher, IMapper mapper)
    : IRequestHandler<CreateUserCommand, UserResponse>
{
    public async Task<UserResponse> Handle(CreateUserCommand request, CancellationToken cancellationToken)
    {
        var username = RequireUsername(request.Username);
        var password = RequirePassword(request.Password);

        var admin = Admin.Create(username, hasher.Hash(password), request.Role);

        if (!await admins.TryAddAsync(admin, cancellationToken))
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
