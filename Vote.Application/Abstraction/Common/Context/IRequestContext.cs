namespace Vote.Application.Abstraction.Common.Context;

public interface IRequestContext
{
    bool IsAdminPortal { get; }
    public string? CurrentSlug { get; }
    Guid CurrentElectionId { get; }
    PortalType? CurrentPortal { get; }
}