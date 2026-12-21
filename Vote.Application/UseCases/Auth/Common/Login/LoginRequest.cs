using System.Text.Json.Serialization;

namespace Vote.Application.UseCases.Auth.Common.Login;

[JsonUnmappedMemberHandling(JsonUnmappedMemberHandling.Disallow)]
public sealed record LoginRequest(string Username, string Password);
