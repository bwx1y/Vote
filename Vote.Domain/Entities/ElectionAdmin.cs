using Vote.Domain.Common;

namespace Vote.Domain.Entities;

public class ElectionAdmin
{
    public Guid ElectionId { get; private set; }
    public virtual Election Election { get; private set; } = null!;

    public Guid AdminId { get; private set; }
    public virtual Admin Admin { get; private set; } = null!;
    
    public DateTime AssignedAt { get; private set; }

    private ElectionAdmin()
    {
    }

    private ElectionAdmin(Admin admin, Election election)
    {
        ElectionId = election.Id;
        AdminId = admin.Id;
        Election = election;
        Admin = admin;
        AssignedAt = DateTime.UtcNow;
    }

    public static ElectionAdmin Create(Admin admin, Election election)
    {
        return new ElectionAdmin(admin, election);
    }
}