using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Vote.Application.Abstraction.Common.Context;
using Vote.Application.UseCases.Auth.Common;
using Vote.Application.UseCases.Auth.Common.Login;
using Vote.Application.UseCases.Auth.Common.Refresh;
using Vote.WebApi.Common.Models;

namespace Vote.WebApi.Controllers;

[Route("api/[controller]")]
[ApiController]
[ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
public sealed class AuthController(IMediator mediator, IRequestContext context) : ControllerBase
{
    [HttpPost("login")]
    [AllowAnonymous]
    [EndpointSummary("Log in as admin or voter")]
    [EndpointDescription("Authenticates an admin on the admin portal or a voter on an election subdomain.")]
    public async Task<ApiResponse<AuthResponse>> Login([FromBody] LoginRequest request, CancellationToken cancellationToken)
    {
        var command = new LoginCommand(request.Username, request.Password, context.IsAdminPortal);
        var result = await mediator.Send(command, cancellationToken);
        return ApiResponse<AuthResponse>.Ok(result);
    }

    [HttpPost("refresh")]
    [AllowAnonymous]
    [EndpointSummary("Refresh session tokens")]
    [EndpointDescription("Exchanges a valid refresh token for a new access token and refresh token.")]
    public async Task<ApiResponse<AuthResponse>> Refresh([FromBody] RefreshRequest request, CancellationToken cancellationToken)
    {
        var result = await mediator.Send(new RefreshSessionCommand(request.RefreshToken), cancellationToken);
        return ApiResponse<AuthResponse>.Ok(result);
    }
}
