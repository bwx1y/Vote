using System.Text.Json.Serialization;

namespace Vote.Application.UseCases.Profile.UpdateProfile;

[JsonUnmappedMemberHandling(JsonUnmappedMemberHandling.Disallow)]
public sealed record ProfileRequest(string? Username, string? FullName);