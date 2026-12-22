using System.Security.Claims;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Vote.Application.Abstraction.Common.Context;
using Vote.Application.UseCases.Auth.Common;
using Vote.Application.UseCases.Auth.Common.Login;
using Vote.Application.UseCases.Auth.Common.Logout;
using Vote.Application.UseCases.Auth.Common.Refresh;
using Vote.WebApi.Common.Models;

namespace Vote.WebApi.Controllers;

[Route("api/auth")]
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
        var (electionId, electionSlug) = CurrentElectionContext;
        var command = new LoginCommand(request.Username, request.Password, context.IsAdminPortal, electionId, electionSlug);
        var result = await mediator.Send(command, cancellationToken);
        return ApiResponse<AuthResponse>.Ok(result);
    }

    [HttpPost("refresh")]
    [AllowAnonymous]
    [EndpointSummary("Refresh session tokens")]
    [EndpointDescription("Exchanges a valid refresh token for a new access token and refresh token.")]
    public async Task<ApiResponse<AuthResponse>> Refresh([FromBody] RefreshRequest request, CancellationToken cancellationToken)
    {
        var (electionId, electionSlug) = CurrentElectionContext;
        var result = await mediator.Send(new RefreshSessionCommand(request.RefreshToken, electionId, electionSlug), cancellationToken);
        return ApiResponse<AuthResponse>.Ok(result);
    }

    [HttpPost("logout")]
    [Authorize]
    [EndpointSummary("Log out current session")]
    [EndpointDescription("Revokes the supplied refresh token when it belongs to the authenticated account.")]
    public async Task<ApiResponse> Logout([FromBody] RefreshRequest request, CancellationToken cancellationToken)
    {
        await mediator.Send(new LogoutCommand(AccountId, IsAdmin, request.RefreshToken), cancellationToken);
        return ApiResponse.Ok("Logged out.");
    }

    private (Guid? ElectionId, string? ElectionSlug) CurrentElectionContext
    {
        get
        {
            var electionId = context.CurrentElectionId;
            return electionId == Guid.Empty ? (null, null) : (electionId, context.CurrentSlug);
        }
    }

    private Guid AccountId => Guid.TryParse(User.FindFirstValue(ClaimTypes.Sid), out var id)
        ? id
        : throw new UnauthorizedAccessException("Invalid account identity.");

    private bool IsAdmin => User.FindFirst(ClaimTypes.Role) is not null;
}
