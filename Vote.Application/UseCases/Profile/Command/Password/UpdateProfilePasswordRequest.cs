using System.Text.Json.Serialization;

namespace Vote.Application.UseCases.Profile.Command.Password;

[JsonUnmappedMemberHandling(JsonUnmappedMemberHandling.Disallow)]
public sealed record UpdateProfilePasswordRequest(string? CurrentPassword, string? NewPassword);
