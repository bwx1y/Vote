using System.Security.Claims;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Vote.Application.Abstraction.Common.Context;
using Vote.Application.UseCases.Candidates.Command.Create;
using Vote.Application.UseCases.Candidates.Command.Delete;
using Vote.Application.UseCases.Candidates.Command.Update;
using Vote.Application.UseCases.Candidates.Common;
using Vote.Application.UseCases.Candidates.Query.Get;
using Vote.Application.UseCases.Candidates.Query.GetById;
using Vote.Domain.Enums;
using Vote.WebApi.Common;
using Vote.WebApi.Common.Models;

namespace Vote.WebApi.Controllers;

[Route("api/elections/{electionId:guid}/candidates")]
[ApiController]
public class CandidateController(IMediator mediator) : ControllerBase
{
    [HttpGet]
    [AllowAnonymous]
    [EndpointSummary("List election candidates")]
    [EndpointDescription("Retrieves a paginated list of candidates for an election with optional name search. Public across all portals.")]
    public async Task<ApiResponse<ICollection<CandidateResponse>>> GetAll(
        Guid electionId,
        [FromQuery] int page = 1,
        [FromQuery] int limit = 10,
        [FromQuery] string? search = null,
        CancellationToken cancellationToken = default)
    {
        var result = await mediator.Send(
            new GetCandidatesQuery(electionId, page, limit, search),
            cancellationToken);

        return ApiResponse<ICollection<CandidateResponse>>.Ok(
            result.Items,
            new PaginationMeta(result.Page, result.PageSize, result.HasNextPage));
    }

    [HttpGet("{id:guid}")]
    [AllowAnonymous]
    [EndpointSummary("Get candidate by ID")]
    [EndpointDescription("Retrieves a single candidate in an election by ID. Public across all portals.")]
    public async Task<ApiResponse<CandidateResponse>> GetById(
        Guid electionId,
        Guid id,
        CancellationToken cancellationToken)
    {
        var candidate = await mediator.Send(new GetCandidateByIdQuery(electionId, id), cancellationToken);
        return ApiResponse<CandidateResponse>.Ok(candidate);
    }

    [HttpPost]
    [RequirePortal(PortalType.Admin)]
    [Authorize(Roles = nameof(AdminRole.Admin))]
    [EndpointSummary("Create candidate")]
    [EndpointDescription("Creates a new candidate in an election. Admin role assigned to the election only, via the admin portal.")]
    public async Task<ApiResponse<CandidateResponse>> Create(
        Guid electionId,
        [FromBody] CreateCandidateRequest request,
        CancellationToken cancellationToken)
    {
        var candidate = await mediator.Send(
            new CreateCandidateCommand(
                electionId,
                AccountId,
                request.OrderNumber,
                request.Name,
                request.PictureUrl,
                request.Description),
            cancellationToken);

        return ApiResponse<CandidateResponse>.Created(candidate);
    }

    [HttpPut("{id:guid}")]
    [RequirePortal(PortalType.Admin)]
    [Authorize(Roles = nameof(AdminRole.Admin))]
    [EndpointSummary("Update candidate")]
    [EndpointDescription("Updates a candidate in an election. Admin role assigned to the election only, via the admin portal.")]
    public async Task<ApiResponse<CandidateResponse>> Update(
        Guid electionId,
        Guid id,
        [FromBody] UpdateCandidateRequest request,
        CancellationToken cancellationToken)
    {
        var candidate = await mediator.Send(
            new UpdateCandidateCommand(
                electionId,
                AccountId,
                id,
                request.OrderNumber,
                request.Name,
                request.PictureUrl,
                request.Description),
            cancellationToken);

        return ApiResponse<CandidateResponse>.Ok(candidate);
    }

    [HttpDelete("{id:guid}")]
    [RequirePortal(PortalType.Admin)]
    [Authorize(Roles = nameof(AdminRole.Admin))]
    [EndpointSummary("Delete candidate")]
    [EndpointDescription("Soft-deletes a candidate in an election. Admin role assigned to the election only, via the admin portal.")]
    public async Task<ApiResponse> Delete(
        Guid electionId,
        Guid id,
        CancellationToken cancellationToken)
    {
        await mediator.Send(new DeleteCandidateCommand(electionId, AccountId, id), cancellationToken);
        return ApiResponse.Ok("Candidate deleted.");
    }

    private Guid AccountId => Guid.TryParse(User.FindFirstValue(ClaimTypes.Sid), out var id)
        ? id
        : throw new UnauthorizedAccessException("Invalid account identity.");
}
