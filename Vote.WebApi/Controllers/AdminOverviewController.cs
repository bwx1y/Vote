using System.Security.Claims;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Vote.Application.Abstraction.Common.Context;
using Vote.Application.UseCases.Overview.Admin;
using Vote.Domain.Enums;
using Vote.WebApi.Common;
using Vote.WebApi.Common.Models;

namespace Vote.WebApi.Controllers;

[Route("api/admin/overview")]
[ApiController]
[RequirePortal(PortalType.Admin)]
[Authorize(Roles = $"{nameof(AdminRole.Admin)},{nameof(AdminRole.SuperAdmin)}")]
public sealed class AdminOverviewController(IMediator mediator) : ControllerBase
{
    [HttpGet]
    [EndpointSummary("Get admin dashboard overview")]
    [EndpointDescription("Retrieves election summary, readiness alerts, 24-hour vote trend, active live counts, and top voter groups scoped to the authenticated admin's assigned elections.")]
    public async Task<ApiResponse<AdminOverviewResponse>> Get(
        [FromQuery] Guid? electionId = null,
        CancellationToken cancellationToken = default)
    {
        var overview = await mediator.Send(
            new GetAdminOverviewQuery(AccountId, electionId),
            cancellationToken);

        return ApiResponse<AdminOverviewResponse>.Ok(overview);
    }

    private Guid AccountId => Guid.TryParse(User.FindFirstValue(ClaimTypes.Sid), out var id)
        ? id
        : throw new UnauthorizedAccessException("Invalid account identity.");
}
