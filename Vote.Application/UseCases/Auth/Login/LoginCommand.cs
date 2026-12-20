using MediatR;
using Vote.Application.UseCases.Auth.Common;

namespace Vote.Application.UseCases.Auth.Login;

public record LoginCommand(string Username, string Password, bool IsAdminPortal): IRequest<AuthResponse>;