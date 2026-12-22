using Vote.Domain.Common;
using Vote.Domain.Enums;

namespace Vote.Domain.Entities;

public class Election : SoftDeletableEntity
{
    public string Title { get; private set; } = null!;
    public string Slug { get; private set; } = null!;
    public DateTime StartAt { get; private set; }
    public DateTime EndAt { get; private set; }
    public ElectionStatus Status { get; private set; }
    public virtual ICollection<ElectionAdmin> ListElectionAdmin { get; private set; } = new List<ElectionAdmin>();
    public virtual ICollection<Vote> ListVote { get; private set; } = new List<Vote>();
    public virtual ICollection<Candidate> ListCandidate { get; private set; } = new List<Candidate>();

    private Election()
    {
    }

    private Election(string title, string slug, ElectionStatus status, DateTime startAt, DateTime endAt)
    {
        Title = title;
        Slug = slug;
        StartAt = startAt;
        EndAt = endAt;
        Status = status;
    }

    public static Election Create(string title, string slug, ElectionStatus status, DateTime startAt, DateTime endAt)
    {
        return new Election(title, slug, status, startAt, endAt);
    }
}