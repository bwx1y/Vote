using MapsterMapper;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Vote.Application.Abstraction.Common.Context;
using Vote.Application.UseCases.Auth.Common;
using Vote.Application.UseCases.Auth.Login;
using Vote.Application.UseCases.Auth.Refresh;
using Vote.WebApi.Common.Models;

namespace Vote.WebApi.Controllers
{
    [Route("api/[controller]")]
    [ApiController]
    [ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
    public class AuthController(IMediator mediator, IMapper mapper, IRequestContext context) : ControllerBase
    {
        [HttpPost("login")]
        [AllowAnonymous]
        public async Task<ApiResponse<AuthResponse>> Login([FromBody] LoginRequest req, CancellationToken cancellationToken)
        {
            var command = mapper.Map<LoginCommand>(req) with { IsAdminPortal = context.IsAdminPortal };
            var result = await mediator.Send(command, cancellationToken);
            return ApiResponse<AuthResponse>.Ok(result);
        }

        [HttpPost("refresh")]
        [AllowAnonymous]
        public async Task<ApiResponse<AuthResponse>> Refresh([FromBody] RefreshSessionCommand request, CancellationToken cancellationToken)
        {
            var result = await mediator.Send(request, cancellationToken);
            return ApiResponse<AuthResponse>.Ok(result);
        }
    }
}