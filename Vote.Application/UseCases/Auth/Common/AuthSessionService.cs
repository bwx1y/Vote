using System.Security.Cryptography;
using System.Text;
using MapsterMapper;
using Vote.Application.Abstraction.Persistence.Repository;
using Vote.Application.Abstraction.Security;
using Vote.Domain.Entities;

namespace Vote.Application.UseCases.Auth.Common;

public sealed class AuthSessionService(IRefreshTokenRepository refreshTokens, IJwtTokenGenerator generator, IMapper mapper)
{
    public Task<AuthResponse> IssueAsync(Admin admin, CancellationToken cancellationToken) =>
        IssueAsync(admin, null, null, cancellationToken);

    public Task<AuthResponse> IssueAsync(Voter voter, CancellationToken cancellationToken) =>
        IssueAsync(null, voter, null, cancellationToken);

    public async Task<AuthResponse> RefreshAsync(string? credential, CancellationToken cancellationToken)
    {
        if (credential is null || credential.Length is <= 33 or > 256 || credential[32] != '.' ||
            !Guid.TryParseExact(credential.AsSpan(0, 32), "N", out var id))
            throw InvalidRefreshToken();

        var current = await refreshTokens.FindActiveAsync(id, Hash(credential[33..]), DateTime.UtcNow, cancellationToken)
                      ?? throw InvalidRefreshToken();
        return await IssueAsync(current.Admin, current.Voter, current, cancellationToken);
    }

    private async Task<AuthResponse> IssueAsync(Admin? admin, Voter? voter, RefreshToken? current, CancellationToken cancellationToken)
    {
        var now = DateTime.UtcNow;
        if (current is not null && !current.IsActive(now))
            throw InvalidRefreshToken();

        var expiresAt = current?.ExpiresAtUtc ?? now.AddDays(5);
        var secret = generator.GenerateRefreshToken();
        var hash = Hash(secret);
        var replacement = admin is not null
            ? RefreshToken.CreateForAdmin(admin, hash, expiresAt)
            : RefreshToken.CreateForVoter(voter!, hash, expiresAt);
        var accessToken = admin is not null ? generator.GenerateAccessToken(admin) : generator.GenerateAccessToken(voter!);
        var response = admin is not null ? mapper.Map<AuthResponse>(admin) : mapper.Map<AuthResponse>(voter!);
        var expiresAtEpochMs = new DateTimeOffset(expiresAt, TimeSpan.Zero).ToUnixTimeMilliseconds();
        response.Token = new Token(accessToken, $"{replacement.Id:N}.{secret}", expiresAtEpochMs);

        if (current is null)
            await refreshTokens.AddAsync(replacement, cancellationToken);
        else if (!await refreshTokens.TryRotateAsync(current, replacement, now, cancellationToken))
            throw InvalidRefreshToken();

        return response;
    }

    private static string Hash(string secret) => Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(secret)));

    private static UnauthorizedAccessException InvalidRefreshToken() => new("Invalid or expired refresh token.");
}
