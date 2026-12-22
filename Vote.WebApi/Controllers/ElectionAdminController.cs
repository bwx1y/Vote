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
    [EndpointSummary("Daftar admin pada election")]
    [EndpointDescription("Mengambil daftar admin yang di-assign ke election tertentu. Khusus SuperAdmin di portal admin.")]
    public async Task<ApiResponse<ICollection<ElectionAdminResponse>>> GetAll(
        Guid electionId,
        CancellationToken cancellationToken)
    {
        var admins = await mediator.Send(new GetElectionAdminsQuery(electionId), cancellationToken);
        return ApiResponse<ICollection<ElectionAdminResponse>>.Ok(admins);
    }

    [HttpPost]
    [EndpointSummary("Assign admin ke election")]
    [EndpointDescription("Menugaskan seorang admin untuk mengelola election tertentu. Khusus SuperAdmin di portal admin.")]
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
    [EndpointSummary("Hapus admin dari election")]
    [EndpointDescription("Mencabut penugasan admin dari election tertentu. Khusus SuperAdmin di portal admin.")]
    public async Task<ApiResponse> Remove(
        Guid electionId,
        Guid adminId,
        CancellationToken cancellationToken)
    {
        await mediator.Send(new RemoveElectionAdminCommand(electionId, adminId), cancellationToken);
        return ApiResponse.Ok("Election admin removed.");
    }
}
