using Vote.Domain.Common;

namespace Vote.Domain.Entities;

public class Candidate: SoftDeletableEntity
{
    public int OrderNumber { get; private set; }
    public string Name { get; private set; } = null!;
    public string PictureUrl { get; private set; } = null!;
    public string Description { get; private set; } = null!;
    
    public Guid ElectionId { get; private set; }
    public virtual Election Election { get; private set; } = null!;
    public virtual ICollection<Vote> ListVote { get; private set; } = new List<Vote>();

    private Candidate()
    {
    }

    private Candidate(int orderNumber, string name, string pictureUrl, string description, Election election)
    {
        ArgumentOutOfRangeException.ThrowIfNegative(orderNumber);
        
        OrderNumber = orderNumber;
        Name = name;
        PictureUrl = pictureUrl;
        Description = description;
        ElectionId = election.Id;
        Election = election;
    }

    public static Candidate Create(int orderNumber, string name, string pictureUrl, string description, Election election)
    {
        return new Candidate(orderNumber, name, pictureUrl, description, election);
    }

    public void Update(int orderNumber, string name, string pictureUrl, string description)
    {
        ArgumentOutOfRangeException.ThrowIfNegative(orderNumber);
        
        OrderNumber = orderNumber;
        Name = name;
        PictureUrl = pictureUrl;
        Description = description;
        MarkAsUpdate(DateTime.UtcNow);
    }
}