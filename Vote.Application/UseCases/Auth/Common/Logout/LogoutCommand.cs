using MediatR;
using Vote.Application.UseCases.Auth.Common;

namespace Vote.Application.UseCases.Auth.Common.Logout;

public sealed record LogoutCommand(Guid AccountId, bool IsAdmin, string? RefreshToken) : IRequest;

public sealed class LogoutHandler(AuthSessionService sessions) : IRequestHandler<LogoutCommand>
{
    public Task Handle(LogoutCommand request, CancellationToken cancellationToken) =>
        sessions.LogoutAsync(request.RefreshToken, request.AccountId, request.IsAdmin, cancellationToken);
}
