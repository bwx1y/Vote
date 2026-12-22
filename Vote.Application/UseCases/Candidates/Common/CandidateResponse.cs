namespace Vote.Application.UseCases.Candidates.Common;

public sealed class CandidateResponse
{
    public Guid Id { get; init; }
    public Guid ElectionId { get; init; }
    public int OrderNumber { get; init; }
    public string Name { get; init; } = string.Empty;
    public string PictureUrl { get; init; } = string.Empty;
    public string Description { get; init; } = string.Empty;
    public DateTime CreatedAt { get; init; }
    public DateTime? ModifiedAt { get; init; }
}
