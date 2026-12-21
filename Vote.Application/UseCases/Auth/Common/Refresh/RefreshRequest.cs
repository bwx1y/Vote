using System.Text.Json.Serialization;

namespace Vote.Application.UseCases.Auth.Common.Refresh;

[JsonUnmappedMemberHandling(JsonUnmappedMemberHandling.Disallow)]
public sealed record RefreshRequest(string? RefreshToken);
