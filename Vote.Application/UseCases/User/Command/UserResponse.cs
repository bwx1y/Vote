using Vote.Domain.Enums;

namespace Vote.Application.UseCases.User.Command;

public sealed class UserResponse
{
    public Guid Id { get; init; }
    public string Username { get; init; } = string.Empty;
    public AdminRole Role { get; init; }
    public DateTime CreatedAt { get; init; }
    public DateTime? ModifiedAt { get; init; }
}
