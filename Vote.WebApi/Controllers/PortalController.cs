using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Vote.Application.Abstraction.Common.Context;
using Vote.Application.Abstraction.Services;
using Vote.Application.UseCases.Portal.Common;
using Vote.WebApi.Common.Models;

namespace Vote.WebApi.Controllers;

[Route("api/portal/config")]
[ApiController]
public sealed class PortalController(IRequestContext requestContext, IPortalConfigService portals) : ControllerBase
{
    [HttpGet]
    [AllowAnonymous]
    [EndpointSummary("Get portal configuration")]
    [EndpointDescription("Resolves portal type and election branding settings from the active subdomain or origin. Public across all portals.")]
    public async Task<ApiResponse<PortalConfigResponse>> Get(CancellationToken cancellationToken)
    {
        if (requestContext.IsAdminPortal)
            return ApiResponse<PortalConfigResponse>.Ok(new PortalConfigResponse("Admin", null));

        var slug = requestContext.CurrentSlug;
        if (string.IsNullOrWhiteSpace(slug))
            throw new KeyNotFoundException("Portal not found.");

        var election = await portals.GetElectionBySlugAsync(slug, cancellationToken);
        return ApiResponse<PortalConfigResponse>.Ok(new PortalConfigResponse("Election", election));
    }
}
