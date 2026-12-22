using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Vote.Application.Abstraction.Common.Context;
using Vote.Application.UseCases.Overview.SuperAdmin;
using Vote.Domain.Enums;
using Vote.WebApi.Common;
using Vote.WebApi.Common.Models;

namespace Vote.WebApi.Controllers;

[Route("api/superadmin/overview")]
[ApiController]
[RequirePortal(PortalType.Admin)]
[Authorize(Roles = nameof(AdminRole.SuperAdmin))]
public sealed class SuperAdminOverviewController(IMediator mediator) : ControllerBase
{
    [HttpGet]
    [EndpointSummary("Get superadmin dashboard overview")]
    [EndpointDescription("Retrieves global platform summary, election metrics, health alerts, 24-hour vote trend, and recent active sessions. SuperAdmin only on the admin portal.")]
    public async Task<ApiResponse<SuperAdminOverviewResponse>> Get(
        [FromQuery] ElectionStatus? status = null,
        [FromQuery] string? search = null,
        CancellationToken cancellationToken = default)
    {
        var overview = await mediator.Send(
            new GetSuperAdminOverviewQuery(status, search),
            cancellationToken);

        return ApiResponse<SuperAdminOverviewResponse>.Ok(overview);
    }
}
