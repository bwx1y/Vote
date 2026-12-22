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
        IssueAsync(admin, null, null, null, null, cancellationToken);

    public Task<AuthResponse> IssueAsync(Voter voter, Guid? electionId, string? electionSlug, CancellationToken cancellationToken) =>
        IssueAsync(null, voter, null, electionId, electionSlug, cancellationToken);

    public async Task<AuthResponse> RefreshAsync(
        string? credential,
        Guid? electionId,
        string? electionSlug,
        CancellationToken cancellationToken)
    {
        var (id, secret) = ParseCredential(credential);
        var current = await refreshTokens.FindActiveAsync(id, Hash(secret), DateTime.UtcNow, cancellationToken)
                      ?? throw InvalidRefreshToken();
        return await IssueAsync(current.Admin, current.Voter, current, electionId, electionSlug, cancellationToken);
    }

    public async Task LogoutAsync(
        string? credential,
        Guid accountId,
        bool isAdmin,
        CancellationToken cancellationToken)
    {
        var (id, secret) = ParseCredential(credential);
        if (!await refreshTokens.RevokeOwnedAsync(id, Hash(secret), accountId, isAdmin, DateTime.UtcNow, cancellationToken))
            throw InvalidRefreshToken();
    }

    private async Task<AuthResponse> IssueAsync(
        Admin? admin,
        Voter? voter,
        RefreshToken? current,
        Guid? electionId,
        string? electionSlug,
        CancellationToken cancellationToken)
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
        if (voter is not null)
        {
            response.ElectionId = electionId is { } id && id != Guid.Empty ? id : null;
            response.ElectionSlug = electionId is { } election && election != Guid.Empty ? electionSlug : null;
        }

        var expiresAtEpochMs = new DateTimeOffset(expiresAt, TimeSpan.Zero).ToUnixTimeMilliseconds();
        response.Token = new Token(accessToken, $"{replacement.Id:N}.{secret}", expiresAtEpochMs);

        if (current is null)
            await refreshTokens.AddAsync(replacement, cancellationToken);
        else if (!await refreshTokens.TryRotateAsync(current, replacement, now, cancellationToken))
            throw InvalidRefreshToken();

        return response;
    }

    private static (Guid Id, string Secret) ParseCredential(string? credential)
    {
        if (credential is null || credential.Length is <= 33 or > 256 || credential[32] != '.' ||
            !Guid.TryParseExact(credential.AsSpan(0, 32), "N", out var id))
            throw InvalidRefreshToken();

        return (id, credential[33..]);
    }

    private static string Hash(string secret) => Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(secret)));

    private static UnauthorizedAccessException InvalidRefreshToken() => new("Invalid or expired refresh token.");
}
