using Vote.Domain.Common;

namespace Vote.Domain.Entities;

public class Voter: SoftDeletableEntity
{
    public string Identifier { get; private set; } = null!;
    public string FullName { get; private set; } = null!;

    public string HashPassword { get; private set; } = null!;
    public string GroupLabel { get; private set; } = null!;

    private Voter()
    {
    }

    private Voter(string identifier, string fullName, string hashPassword, string groupLabel)
    {
        Identifier = identifier;
        FullName = fullName;
        HashPassword = hashPassword;
        GroupLabel = groupLabel;
    }

    public void ChangeFullName(string fullName)
    {
        FullName = fullName;
        MarkAsUpdate(DateTime.UtcNow);
    }

    public void Update(string identifier, string fullName, string groupLabel)
    {
        Identifier = identifier;
        FullName = fullName;
        GroupLabel = groupLabel;
        MarkAsUpdate(DateTime.UtcNow);
    }

    public void ChangePassword(string hashPassword)
    {
        HashPassword = hashPassword;
        MarkAsUpdate(DateTime.UtcNow);
    }

    public static Voter Create(string identifier, string fullName, string hashPassword, string groupLabel)
    {
        return new Voter(identifier, fullName, hashPassword, groupLabel);
    }
}