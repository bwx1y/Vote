using System.Text.Json.Serialization;
using Vote.Domain.Enums;

namespace Vote.Application.UseCases.Profile.Common;

public sealed class ProfileResponse
{
    public Guid Id { get; init; }
    public string Identifier { get; init; } = string.Empty;
    public string? FullName { get; init; }
    public string? GroupLabel { get; init; }
    [JsonIgnore(Condition = JsonIgnoreCondition.Never)]
    public AdminRole? Role { get; init; }
    public string UserType { get; init; } = string.Empty;
}
