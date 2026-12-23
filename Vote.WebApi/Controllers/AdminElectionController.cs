using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Vote.Application.Abstraction.Common.Context;
using Vote.Application.Abstraction.Services;
using Vote.Application.UseCases.Elections.Common;
using Vote.Domain.Enums;
using Vote.WebApi.Common;
using Vote.WebApi.Common.Models;

namespace Vote.WebApi.Controllers;

[Route("api/admin/elections")]
[ApiController]
[RequirePortal(PortalType.Admin)]
[Authorize(Roles = $"{nameof(AdminRole.Admin)},{nameof(AdminRole.SuperAdmin)}")]
public sealed class AdminElectionController(IAdminElectionService elections) : ControllerBase
{
    [HttpGet]
    [EndpointSummary("List manageable elections")]
    [EndpointDescription("Retrieves elections assigned to the authenticated admin, or all elections for SuperAdmin, via the admin portal.")]
    public async Task<ApiResponse<IReadOnlyCollection<AdminElectionItem>>> Get(CancellationToken cancellationToken)
    {
        var result = await elections.GetAsync(AccountId, User.IsInRole(nameof(AdminRole.SuperAdmin)), cancellationToken);
        return ApiResponse<IReadOnlyCollection<AdminElectionItem>>.Ok(result);
    }

    private Guid AccountId => Guid.TryParse(User.FindFirstValue(ClaimTypes.Sid), out var id)
        ? id
        : throw new UnauthorizedAccessException("Invalid account identity.");
}
