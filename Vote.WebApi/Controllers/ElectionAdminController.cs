using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Vote.Application.Abstraction.Common.Context;
using Vote.Application.UseCases.ElectionAdmins.Command.Assign;
using Vote.Application.UseCases.ElectionAdmins.Command.Remove;
using Vote.Application.UseCases.ElectionAdmins.Common;
using Vote.Application.UseCases.ElectionAdmins.Query.Get;
using Vote.Domain.Enums;
using Vote.WebApi.Common;
using Vote.WebApi.Common.Models;

namespace Vote.WebApi.Controllers;

[Route("api/elections/{electionId:guid}/admins")]
[ApiController]
[RequirePortal(PortalType.Admin)]
[Authorize(Roles = nameof(AdminRole.SuperAdmin))]
public class ElectionAdminController(IMediator mediator) : ControllerBase
{
    [HttpGet]
    [EndpointSummary("List election admins")]
    [EndpointDescription("Retrieves all admins assigned to a specific election. SuperAdmin only on the admin portal.")]
    public async Task<ApiResponse<ICollection<ElectionAdminResponse>>> GetAll(
        Guid electionId,
        CancellationToken cancellationToken)
    {
        var admins = await mediator.Send(new GetElectionAdminsQuery(electionId), cancellationToken);
        return ApiResponse<ICollection<ElectionAdminResponse>>.Ok(admins);
    }

    [HttpPost]
    [EndpointSummary("Assign admin to election")]
    [EndpointDescription("Assigns an admin to manage a specific election. SuperAdmin only on the admin portal.")]
    public async Task<ApiResponse<ElectionAdminResponse>> Assign(
        Guid electionId,
        [FromBody] AssignElectionAdminRequest request,
        CancellationToken cancellationToken)
    {
        var admin = await mediator.Send(
            new AssignElectionAdminCommand(electionId, request.AdminId),
            cancellationToken);

        return ApiResponse<ElectionAdminResponse>.Created(admin);
    }

    [HttpDelete("{adminId:guid}")]
    [EndpointSummary("Remove admin from election")]
    [EndpointDescription("Removes an admin assignment from a specific election. SuperAdmin only on the admin portal.")]
    public async Task<ApiResponse> Remove(
        Guid electionId,
        Guid adminId,
        CancellationToken cancellationToken)
    {
        await mediator.Send(new RemoveElectionAdminCommand(electionId, adminId), cancellationToken);
        return ApiResponse.Ok("Election admin removed.");
    }
}
