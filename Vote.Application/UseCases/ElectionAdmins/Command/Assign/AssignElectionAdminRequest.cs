using System.Text.Json.Serialization;

namespace Vote.Application.UseCases.ElectionAdmins.Command.Assign;

[JsonUnmappedMemberHandling(JsonUnmappedMemberHandling.Disallow)]
public sealed record AssignElectionAdminRequest(Guid AdminId);
