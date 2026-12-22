using MediatR;
using Vote.Application.Abstraction.Persistence.Repository;
using Vote.Application.Abstraction.Security;

namespace Vote.Application.UseCases.Profile.Command.Password;

public sealed record UpdateProfilePasswordCommand(
    Guid AccountId,
    bool IsAdmin,
    string? CurrentPassword,
    string? NewPassword) : IRequest;

public sealed class UpdateProfilePasswordHandler(
    IAdminRepository admins,
    IVoterRepository voters,
    IPasswordHasher hasher,
    IRefreshTokenRepository refreshTokens)
    : IRequestHandler<UpdateProfilePasswordCommand>
{
    public async Task Handle(UpdateProfilePasswordCommand request, CancellationToken cancellationToken)
    {
        if (request.IsAdmin)
        {
            var admin = await admins.FindByIdAsync(request.AccountId, cancellationToken)
                        ?? throw new UnauthorizedAccessException("Account not found.");
            VerifyCurrentPassword(admin.HashPassword, request.CurrentPassword);
            admin.ChangePassword(hasher.Hash(RequirePassword(request.NewPassword)));
        }
        else
        {
            var voter = await voters.FindByIdAsync(request.AccountId, cancellationToken)
                        ?? throw new UnauthorizedAccessException("Account not found.");
            VerifyCurrentPassword(voter.HashPassword, request.CurrentPassword);
            voter.ChangePassword(hasher.Hash(RequirePassword(request.NewPassword)));
        }

        await refreshTokens.RevokeAllActiveForOwnerAsync(
            request.AccountId, request.IsAdmin, DateTime.UtcNow, cancellationToken);
    }

    private void VerifyCurrentPassword(string passwordHash, string? currentPassword)
    {
        if (currentPassword is null || !hasher.Verify(passwordHash, currentPassword))
            throw new UnauthorizedAccessException("Current password is invalid.");
    }

    private static string RequirePassword(string? value)
    {
        if (string.IsNullOrWhiteSpace(value) || value.Length is < 8 or > 72)
            throw new ArgumentException("password must contain 8 to 72 characters.");

        return value;
    }
}
