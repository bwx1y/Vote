using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Vote.Application.Abstraction.Services;
using Vote.Application.UseCases.Votes.Common;
using Vote.Domain.Enums;
using Vote.WebApi.Common.Models;

namespace Vote.WebApi.Controllers;

[Route("api/elections/{electionId:guid}/results")]
[ApiController]
[Authorize]
public sealed class ElectionResultsController(IElectionResultsService results) : ControllerBase
{
    [HttpGet]
    [EndpointSummary("Get election results")]
    [EndpointDescription("Retrieves candidate vote tallies and turnout metrics for an election, scoped by authenticated role (SuperAdmin, assigned Admin, or registered Voter).")]
    public async Task<ApiResponse<ElectionResultsResponse>> Get(Guid electionId, CancellationToken cancellationToken)
    {
        var role = User.FindFirstValue(ClaimTypes.Role);
        var accountId = AccountId;
        Guid? adminId = null;
        Guid? voterId = null;
        var isSuperAdmin = false;

        if (role is not null)
        {
            if (!Enum.TryParse<AdminRole>(role, out var adminRole))
                throw new UnauthorizedAccessException("Invalid account role.");

            adminId = accountId;
            isSuperAdmin = adminRole == AdminRole.SuperAdmin;
        }
        else
        {
            voterId = accountId;
        }

        var response = await results.GetAsync(electionId, adminId, isSuperAdmin, voterId, cancellationToken);
        return ApiResponse<ElectionResultsResponse>.Ok(response);
    }

    private Guid AccountId => Guid.TryParse(User.FindFirstValue(ClaimTypes.Sid), out var id)
        ? id
        : throw new UnauthorizedAccessException("Invalid account identity.");
}
