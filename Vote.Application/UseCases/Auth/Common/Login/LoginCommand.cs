using MediatR;
using Vote.Application.Abstraction.Persistence.Repository;
using Vote.Application.Abstraction.Security;
using Vote.Application.UseCases.Auth.Common;

namespace Vote.Application.UseCases.Auth.Common.Login;

public sealed record LoginCommand(
    string Username,
    string Password,
    bool IsAdminPortal,
    Guid? ElectionId = null,
    string? ElectionSlug = null) : IRequest<AuthResponse>;

public sealed class LoginHandler(
    IAdminRepository adminRepository,
    IVoterRepository voterRepository,
    IPasswordHasher hasher,
    AuthSessionService sessions)
    : IRequestHandler<LoginCommand, AuthResponse>
{
    public async Task<AuthResponse> Handle(LoginCommand request, CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(request.Username) || string.IsNullOrWhiteSpace(request.Password))
            throw new ArgumentException("username and password are required.");

        try
        {
            if (request.IsAdminPortal)
            {
                var admin = await adminRepository.FindByUsername(request.Username);
                VerifyPassword(admin.HashPassword, request.Password);

                return await sessions.IssueAsync(admin, cancellationToken);
            }

            var voter = await voterRepository.FindByIdentity(request.Username);
            VerifyPassword(voter.HashPassword, request.Password);

            return await sessions.IssueAsync(voter, request.ElectionId, request.ElectionSlug, cancellationToken);
        }
        catch (KeyNotFoundException)
        {
            throw new UnauthorizedAccessException("Invalid username or identifier");
        }
    }

    private void VerifyPassword(string passwordHash, string password)
    {
        if (!hasher.Verify(passwordHash, password))
        {
            throw new UnauthorizedAccessException("Invalid password");
        }
    }
}
