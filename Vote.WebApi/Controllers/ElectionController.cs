using System.Security.Claims;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Vote.Application.Abstraction.Common.Context;
using Vote.Application.UseCases.Elections.Command.Create;
using Vote.Application.UseCases.Elections.Command.Delete;
using Vote.Application.UseCases.Elections.Command.Update;
using Vote.Application.UseCases.Elections.Command.UpdatePortalSettings;
using Vote.Application.UseCases.Elections.Common;
using Vote.Application.UseCases.Elections.Query.Get;
using Vote.Application.UseCases.Elections.Query.GetById;
using Vote.Domain.Enums;
using Vote.WebApi.Common;
using Vote.WebApi.Common.Models;

namespace Vote.WebApi.Controllers;

[Route("api/elections")]
[ApiController]
public class ElectionController(IMediator mediator) : ControllerBase
{
    [HttpGet]
    [AllowAnonymous]
    [EndpointSummary("List elections")]
    [EndpointDescription("Retrieves a paginated list of elections with optional status and search filtering. Public across all portals.")]
    public async Task<ApiResponse<ICollection<ElectionResponse>>> GetAll(
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = 20,
        [FromQuery(Name = "limit")] int? legacyLimit = null,
        [FromQuery] ElectionStatus? status = null,
        [FromQuery] string? search = null,
        CancellationToken cancellationToken = default)
    {
        var result = await mediator.Send(
            new GetElectionsQuery(page, legacyLimit ?? pageSize, status, search),
            cancellationToken);

        return ApiResponse<ICollection<ElectionResponse>>.Ok(
            result.Items,
            new PaginationMeta(result.Page, result.PageSize, result.TotalCount));
    }

    [HttpGet("{id:guid}")]
    [AllowAnonymous]
    [EndpointSummary("Get election by ID")]
    [EndpointDescription("Retrieves a single election by ID including its portal settings. Public across all portals.")]
    public async Task<ApiResponse<ElectionResponse>> GetById(
        Guid id,
        CancellationToken cancellationToken)
    {
        var election = await mediator.Send(new GetElectionByIdQuery(id), cancellationToken);
        return ApiResponse<ElectionResponse>.Ok(election);
    }

    [HttpPost]
    [RequirePortal(PortalType.Admin)]
    [Authorize(Roles = nameof(AdminRole.SuperAdmin))]
    [EndpointSummary("Create election")]
    [EndpointDescription("Creates a new election with optional portal settings. SuperAdmin only on the admin portal.")]
    public async Task<ApiResponse<ElectionResponse>> Create(
        [FromBody] CreateElectionRequest request,
        CancellationToken cancellationToken)
    {
        var election = await mediator.Send(
            new CreateElectionCommand(
                request.Title,
                request.Slug,
                request.Status,
                request.StartAt,
                request.EndAt,
                request.PortalSettings),
            cancellationToken);

        return ApiResponse<ElectionResponse>.Created(election);
    }

    [HttpPut("{id:guid}")]
    [RequirePortal(PortalType.Admin)]
    [Authorize(Roles = nameof(AdminRole.SuperAdmin))]
    [EndpointSummary("Update election")]
    [EndpointDescription("Updates an election's details and optionally its portal settings. SuperAdmin only on the admin portal.")]
    public async Task<ApiResponse<ElectionResponse>> Update(
        Guid id,
        [FromBody] UpdateElectionRequest request,
        CancellationToken cancellationToken)
    {
        var election = await mediator.Send(
            new UpdateElectionCommand(
                id,
                request.Title,
                request.Slug,
                request.Status,
                request.StartAt,
                request.EndAt,
                request.PortalSettings),
            cancellationToken);

        return ApiResponse<ElectionResponse>.Ok(election);
    }

    [HttpPut("{id:guid}/portal-settings")]
    [RequirePortal(PortalType.Admin)]
    [Authorize(Roles = $"{nameof(AdminRole.Admin)},{nameof(AdminRole.SuperAdmin)}")]
    [EndpointSummary("Update election portal settings")]
    [EndpointDescription("Updates only the JSON portal_settings of an election. Admin must be assigned to the election; SuperAdmin can manage any election from the admin portal.")]
    public async Task<ApiResponse<ElectionResponse>> UpdatePortalSettings(
        Guid id,
        [FromBody] ElectionPortalSettingsInput request,
        CancellationToken cancellationToken)
    {
        var election = await mediator.Send(
            new UpdateElectionPortalSettingsCommand(
                id, AccountId, User.IsInRole(nameof(AdminRole.SuperAdmin)), request),
            cancellationToken);

        return ApiResponse<ElectionResponse>.Ok(election);
    }

    [HttpDelete("{id:guid}")]
    [RequirePortal(PortalType.Admin)]
    [Authorize(Roles = nameof(AdminRole.SuperAdmin))]
    [EndpointSummary("Delete election")]
    [EndpointDescription("Soft-deletes an election by ID. SuperAdmin only on the admin portal.")]
    public async Task<ApiResponse> Delete(
        Guid id,
        CancellationToken cancellationToken)
    {
        await mediator.Send(new DeleteElectionCommand(id), cancellationToken);
        return ApiResponse.Ok("Election deleted.");
    }

    private Guid AccountId => Guid.TryParse(User.FindFirstValue(ClaimTypes.Sid), out var id)
        ? id
        : throw new UnauthorizedAccessException("Invalid account identity.");
}
