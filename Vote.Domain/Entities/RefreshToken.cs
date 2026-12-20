using Vote.Domain.Common;

namespace Vote.Domain.Entities;

public class RefreshToken: BaseEntity
{
    public Guid? AdminId { get; private set; }
    public Admin? Admin { get; private set; }

    public Guid? VoterId { get; private set; }
    public Voter? Voter { get; private set; }

    public string TokenHash { get; private set; } = string.Empty;
    public DateTime ExpiresAtUtc { get; private set; }
    public DateTime? RevokedAtUtc { get; private set; }

    public bool IsRevoked => RevokedAtUtc.HasValue;
    public bool IsActive(DateTime utcNow) => !IsRevoked && ExpiresAtUtc > utcNow;

    private RefreshToken() { }

    private RefreshToken(Guid? adminId, Guid? voterId, string tokenHash, DateTime expiresAtUtc)
    {
        AdminId = adminId;
        VoterId = voterId;
        TokenHash = tokenHash;
        ExpiresAtUtc = expiresAtUtc;
    }

    public static RefreshToken CreateForAdmin(Admin admin, string tokenHash, DateTime expiresAtUtc)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(tokenHash);
        return new RefreshToken(admin.Id, null, tokenHash, expiresAtUtc);
    }

    public static RefreshToken CreateForVoter(Voter voter, string tokenHash, DateTime expiresAtUtc)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(tokenHash);
        return new RefreshToken(null, voter.Id, tokenHash, expiresAtUtc);
    }

    public void Revoke(DateTime utcNow)
    {
        RevokedAtUtc = utcNow;
        MarkAsUpdate(utcNow);
    }
}