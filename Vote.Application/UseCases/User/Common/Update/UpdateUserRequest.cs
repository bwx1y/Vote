using System.Text.Json.Serialization;
using Vote.Domain.Enums;

namespace Vote.Application.UseCases.User.Common.Update;

[JsonUnmappedMemberHandling(JsonUnmappedMemberHandling.Disallow)]
public sealed record UpdateUserRequest(string? Username, string? Password, AdminRole? Role);
