using System.Text.Json.Serialization;

namespace Vote.Application.UseCases.Candidates.Command.Update;

[JsonUnmappedMemberHandling(JsonUnmappedMemberHandling.Disallow)]
public sealed record UpdateCandidateRequest(
    int? OrderNumber,
    string? Name,
    string? PictureUrl,
    string? Description);
