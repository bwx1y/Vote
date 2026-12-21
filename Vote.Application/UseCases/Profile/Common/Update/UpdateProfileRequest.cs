using System.Text.Json.Serialization;

namespace Vote.Application.UseCases.Profile.Common.Update;

[JsonUnmappedMemberHandling(JsonUnmappedMemberHandling.Disallow)]
public sealed record UpdateProfileRequest(string? Username, string? FullName);
