using Vote.Domain.Entities;
using Vote.Domain.Enums;

namespace Vote.Application.UseCases.Profile.Common;

public sealed record ProfileResponse(Guid Id, string Identifier, string? FullName, string? GroupLabel, AdminRole? Role)
{
    public static ProfileResponse From(Admin admin) => new(admin.Id, admin.Username, null, null, admin.Role);

    public static ProfileResponse From(Voter voter) => new(voter.Id, voter.Identifier, voter.FullName, voter.GroupLabel, null);
}