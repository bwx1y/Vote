using System.Text.Json.Serialization;
using Vote.Domain.Enums;

namespace Vote.Application.UseCases.Auth.Common;

public sealed record Token(string Key, string Refresh, long ExpiresIn);

public class AuthResponse
{
    public Guid Id { get; set; }

    public string Identifier { get; set; } = string.Empty;

    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public string? FullName { get; set; } = null;

    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public string? GroupLabel { get; set; } = null;

    [JsonIgnore(Condition = JsonIgnoreCondition.Never)]
    public AdminRole? Role { get; set; }

    public string UserType { get; set; } = string.Empty;

    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public Guid? ElectionId { get; set; }

    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public string? ElectionSlug { get; set; }

    public Token Token { get; set; } = null!;
}