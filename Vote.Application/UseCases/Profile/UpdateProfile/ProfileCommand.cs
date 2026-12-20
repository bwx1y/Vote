using MediatR;
using Vote.Application.UseCases.Profile.Common;

namespace Vote.Application.UseCases.Profile.UpdateProfile;

public sealed record ProfileCommand(Guid AccountId, bool IsAdmin, string? Username, string? FullName)
    : IRequest<ProfileResponse>;