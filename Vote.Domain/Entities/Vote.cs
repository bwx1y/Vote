using Vote.Domain.Common;

namespace Vote.Domain.Entities;

public class Vote: BaseEntity
{
    public Guid CandidateId { get; private set; }
    public virtual Candidate Candidate { get; private set; } = null!;
    
    public Guid ElectionId { get; private set; }
    public virtual Election Election { get; private set; } = null!;

    private Vote()
    {
    }

    private Vote(Candidate candidate, Election election)
    {
        CandidateId = candidate.Id;
        Candidate = candidate;
        
        ElectionId = election.Id;
        Election = election;
    }

    public static Vote Create(Candidate candidate, Election election)
    {
        return new Vote(candidate, election);
    }
}