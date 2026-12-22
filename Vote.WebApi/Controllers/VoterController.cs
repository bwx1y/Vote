using System.Security.Claims;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Vote.Application.Abstraction.Common.Context;
using Vote.Application.UseCases.Voters.Common;
using Vote.Application.UseCases.Voters.Query.Get;
using Vote.Domain.Enums;
using Vote.WebApi.Common;
using Vote.WebApi.Common.Models;

namespace Vote.WebApi.Controllers;

[Route("api/voters")]
[ApiController]
[RequirePortal(PortalType.Admin)]
[Authorize(Roles = $"{nameof(AdminRole.Admin)},{nameof(AdminRole.SuperAdmin)}")]
public class VoterController(IMediator mediator) : ControllerBase
{
    [HttpGet]
    [EndpointSummary("List voters (read-only)")]
    [EndpointDescription("Retrieves a paginated read-only list of voters with optional election, voting status (hasVoted), search, and groupLabel filters. SuperAdmin sees all voters; Admin sees only voters in assigned elections.")]
    public async Task<ApiResponse<ICollection<VoterResponse>>> GetAll(
        [FromQuery] int page = 1,
        [FromQuery] int limit = 10,
        [FromQuery] Guid? electionId = null,
        [FromQuery] bool? hasVoted = null,
        [FromQuery] string? search = null,
        [FromQuery] string? groupLabel = null,
        CancellationToken cancellationToken = default)
    {
        var result = await mediator.Send(
            new GetVotersQuery(
                page,
                limit,
                electionId,
                hasVoted,
                search,
                groupLabel,
                AccountId,
                User.IsInRole(nameof(AdminRole.SuperAdmin))),
            cancellationToken);

        return ApiResponse<ICollection<VoterResponse>>.Ok(
            result.Items,
            new PaginationMeta(result.Page, result.PageSize, result.HasNextPage));
    }

    private Guid AccountId => Guid.TryParse(User.FindFirstValue(ClaimTypes.Sid), out var id)
        ? id
        : throw new UnauthorizedAccessException("Invalid account identity.");
}
