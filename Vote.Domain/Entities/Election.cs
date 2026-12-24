using Vote.Domain.Common;
using Vote.Domain.Enums;
using Vote.Domain.ValueObjects;

namespace Vote.Domain.Entities;

public class Election : SoftDeletableEntity
{
    public string Title { get; private set; } = null!;
    public string Slug { get; private set; } = null!;
    public DateTime StartAt { get; private set; }
    public DateTime EndAt { get; private set; }
    public ElectionStatus Status { get; private set; }
    public ElectionPortalSettings PortalSettings { get; private set; } = null!;
    public virtual ICollection<ElectionAdmin> ListElectionAdmin { get; private set; } = new List<ElectionAdmin>();
    public virtual ICollection<Vote> ListVote { get; private set; } = new List<Vote>();
    public virtual ICollection<Candidate> ListCandidate { get; private set; } = new List<Candidate>();
    public virtual ICollection<Voter> ListVoter { get; private set; } = new List<Voter>();

    private Election()
    {
    }

    private Election(
        string title,
        string slug,
        ElectionStatus status,
        DateTime startAt,
        DateTime endAt,
        ElectionPortalSettings portalSettings)
    {
        Title = title;
        Slug = slug;
        StartAt = startAt;
        EndAt = endAt;
        Status = status;
        PortalSettings = portalSettings;
    }

    public static Election Create(
        string title,
        string slug,
        ElectionStatus status,
        DateTime startAt,
        DateTime endAt,
        ElectionPortalSettings? portalSettings = null)
    {
        return new Election(
            title,
            slug,
            status,
            startAt,
            endAt,
            portalSettings ?? ElectionPortalSettings.Create(title));
    }

    public void Update(string title, string slug, ElectionStatus status, DateTime startAt, DateTime endAt)
    {
        Title = title;
        Slug = slug;
        Status = status;
        StartAt = startAt;
        EndAt = endAt;
        MarkAsUpdate(DateTime.UtcNow);
    }

    public void UpdatePortalSettings(ElectionPortalSettings portalSettings)
    {
        PortalSettings = portalSettings;
        MarkAsUpdate(DateTime.UtcNow);
    }
}