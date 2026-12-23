using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Vote.Application.Abstraction.Common.Context;
using Vote.Application.Abstraction.Services;
using Vote.Application.UseCases.Sessions.Common;
using Vote.Domain.Enums;
using Vote.WebApi.Common;
using Vote.WebApi.Common.Models;

namespace Vote.WebApi.Controllers;

[Route("api/superadmin/sessions")]
[ApiController]
[RequirePortal(PortalType.Admin)]
[Authorize(Roles = nameof(AdminRole.SuperAdmin))]
public sealed class SuperAdminSessionController(ISessionManagementService sessions) : ControllerBase
{
    [HttpGet]
    [EndpointSummary("List refresh sessions")]
    [EndpointDescription("Retrieves a paginated list of refresh token sessions with optional ownerType and activeOnly filtering. SuperAdmin only on the admin portal.")]
    public async Task<ApiResponse<IReadOnlyCollection<SessionListItem>>> Get(
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = 20,
        [FromQuery] string? ownerType = null,
        [FromQuery] bool activeOnly = true,
        CancellationToken cancellationToken = default)
    {
        var result = await sessions.GetAsync(page, pageSize, ownerType, activeOnly, cancellationToken);
        return ApiResponse<IReadOnlyCollection<SessionListItem>>.Ok(
            result.Items,
            new PaginationMeta(result.Page, result.PageSize, result.TotalCount));
    }

    [HttpDelete("{id:guid}")]
    [EndpointSummary("Revoke refresh session")]
    [EndpointDescription("Revokes an active refresh token session by ID. SuperAdmin only on the admin portal.")]
    public async Task<ApiResponse> Revoke(Guid id, CancellationToken cancellationToken)
    {
        await sessions.RevokeAsync(id, cancellationToken);
        return ApiResponse.Ok("Session revoked.");
    }
}
