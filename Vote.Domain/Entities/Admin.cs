using Vote.Domain.Common;
using Vote.Domain.Enums;

namespace Vote.Domain.Entities;

public class Admin: SoftDeletableEntity
{
    public string Username { get; private set; } = null!;
    public string HashPassword { get; private set; } = null!;
    public AdminRole Role { get; private set; }
    
    public virtual ICollection<ElectionAdmin> ListElectionAdmin { get; private set; } = new List<ElectionAdmin>();
    
    private Admin() {}
    
    private Admin(string username, string hashPassword, AdminRole role)
    {   
        Username = username;
        HashPassword = hashPassword;
        Role = role;
    }

    public void Rename(string username)
    {
        Username = username;
        MarkAsUpdate(DateTime.UtcNow);
    }

    public void ChangePassword(string hashPassword)
    {
        HashPassword = hashPassword;
        MarkAsUpdate(DateTime.UtcNow);
    }

    public void ChangeRole(AdminRole role)
    {
        Role = role;
        MarkAsUpdate(DateTime.UtcNow);
    }

    public static Admin Create(string username, string hashPassword, AdminRole role)
    {
        return new Admin(username, hashPassword, role);
    }
}