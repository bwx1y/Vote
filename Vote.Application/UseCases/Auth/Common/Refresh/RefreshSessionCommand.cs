using MediatR;
using Vote.Application.UseCases.Auth.Common;

namespace Vote.Application.UseCases.Auth.Common.Refresh;

public sealed record RefreshSessionCommand(
    string? RefreshToken,
    Guid? ElectionId = null,
    string? ElectionSlug = null) : IRequest<AuthResponse>;

public sealed class RefreshSessionHandler(AuthSessionService sessions) : IRequestHandler<RefreshSessionCommand, AuthResponse>
{
    public Task<AuthResponse> Handle(RefreshSessionCommand request, CancellationToken cancellationToken) =>
        sessions.RefreshAsync(request.RefreshToken, request.ElectionId, request.ElectionSlug, cancellationToken);
}
