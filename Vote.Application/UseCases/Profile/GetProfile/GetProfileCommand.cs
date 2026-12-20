using MediatR;
using Vote.Application.UseCases.Profile.Common;

namespace Vote.Application.UseCases.Profile.GetProfile;

public sealed record GetProfileCommand(Guid AccountId, bool IsAdmin) : IRequest<ProfileResponse>;