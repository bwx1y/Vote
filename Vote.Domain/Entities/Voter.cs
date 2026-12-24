using System.Text.Json;
using Vote.Domain.Common;
using Vote.Domain.ValueObjects;

namespace Vote.Domain.Entities;

public class Voter : SoftDeletableEntity
{
    public string Identifier { get; private set; } = null!;
    public string FullName { get; private set; } = null!;
    public string HashPassword { get; private set; } = null!;
    public string GroupLabel { get; private set; } = null!;
    public bool HasVoted { get; private set; }

    public Guid ElectionId { get; private set; }
    public virtual Election Election { get; private set; } = null!;

    private Voter()
    {
    }

    private Voter(string identifier, string fullName, string hashPassword, string groupLabel, Election election)
    {
        Identifier = identifier;
        FullName = fullName;
        HashPassword = hashPassword;
        GroupLabel = groupLabel;
        ElectionId = election.Id;
        Election = election;
    }

    public static Voter Create(string identifier, string fullName, string hashPassword, string groupLabel, Election election)
    {
        return new Voter(identifier, fullName, hashPassword, groupLabel, election);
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

    public void MarkAsVoted()
    {
        HasVoted = true;
        MarkAsUpdate(DateTime.UtcNow);
    }
}
