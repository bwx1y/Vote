using Vote.Domain.Enums;

namespace Vote.Application.UseCases.ElectionAdmins.Common;

public sealed class ElectionAdminResponse
{
    public Guid ElectionId { get; init; }
    public Guid AdminId { get; init; }
    public string Username { get; init; } = string.Empty;
    public AdminRole Role { get; init; }
    public DateTime AssignedAt { get; init; }
}
