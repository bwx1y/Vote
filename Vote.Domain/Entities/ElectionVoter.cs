using Vote.Domain.Common;

namespace Vote.Domain.Entities;

public class ElectionVoter: BaseEntity
{
    public Guid ElectionId { get; private set; }
    public virtual Election Election { get; private set; } = null!;
    
    public Guid VoterId { get; private set; }
    public virtual Voter Voter { get; private set; } = null!;

    public bool HasVoted { get; private set; }
    public DateTime? VotedAt { get; private set; }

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

    private ElectionVoter(Guid electionId, Guid voterId)
    {
        ElectionId = electionId;
        VoterId = voterId;
    }

    public void MarkAsVoted(DateTime votedAt)
    {
        if (HasVoted) return;

        HasVoted = true;
        VotedAt = votedAt;
        MarkAsUpdate(votedAt);
    }

    public static ElectionVoter Create(Election election, Voter voter)
    {
        return new ElectionVoter(election, voter);
    }

    public static ElectionVoter Create(Guid electionId, Guid voterId)
    {
        return new ElectionVoter(electionId, voterId);
    }
}