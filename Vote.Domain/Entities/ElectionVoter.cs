using Vote.Domain.Common;

namespace Vote.Domain.Entities;

public class ElectionVoter: BaseEntity
{
    public Guid ElectionId { get; private set; }
    public virtual Election Election { get; private set; } = null!;
    
    public Guid VoterId { get; private set; }
    public virtual Voter Voter { get; private set; } = null!;

    private ElectionVoter()
    {
    }

    private ElectionVoter(Election election, Voter voter)
    {
        ElectionId = election.Id;
        VoterId = voter.Id;
        Election = election;
        Voter = voter;
    }

    public static ElectionVoter Create(Election election, Voter voter)
    {
        return new ElectionVoter(election, voter);
    }
}