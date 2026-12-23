using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Vote.Application.Abstraction.Common.Context;
using Vote.Application.Abstraction.Services;
using Vote.Application.UseCases.Voters.Common;
using Vote.Domain.Enums;
using Vote.WebApi.Common;
using Vote.WebApi.Common.Models;

namespace Vote.WebApi.Controllers;

[Route("api/voters")]
[ApiController]
[RequirePortal(PortalType.Admin)]
[Authorize(Roles = $"{nameof(AdminRole.Admin)},{nameof(AdminRole.SuperAdmin)}")]
public class VoterController(IVoterManagementService voters) : ControllerBase
{
    [HttpGet]
    [EndpointSummary("List master voters")]
    [EndpointDescription("Retrieves a paginated list of master voters with optional search, groupLabel, and excludeElectionId filtering. Admin and SuperAdmin on the admin portal.")]
    public async Task<ApiResponse<IReadOnlyCollection<VoterListItem>>> GetAll(
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = 20,
        [FromQuery] string? search = null,
        [FromQuery] string? groupLabel = null,
        [FromQuery] Guid? excludeElectionId = null,
        CancellationToken cancellationToken = default)
    {
        var result = await voters.GetVotersAsync(page, pageSize, search, groupLabel, excludeElectionId, cancellationToken);
        return ApiResponse<IReadOnlyCollection<VoterListItem>>.Ok(
            result.Items,
            new PaginationMeta(result.Page, result.PageSize, result.TotalCount));
    }

    [HttpGet("groups")]
    [EndpointSummary("List voter groups")]
    [EndpointDescription("Retrieves distinct voter group labels along with voter counts per group. Admin and SuperAdmin on the admin portal.")]
    public async Task<ApiResponse<IReadOnlyCollection<VoterGroupCount>>> GetGroups(CancellationToken cancellationToken) =>
        ApiResponse<IReadOnlyCollection<VoterGroupCount>>.Ok(await voters.GetGroupsAsync(cancellationToken));

    [HttpGet("{id:guid}")]
    [Authorize(Roles = nameof(AdminRole.SuperAdmin))]
    [EndpointSummary("Get voter by ID")]
    [EndpointDescription("Retrieves master voter details and assigned elections by voter ID. SuperAdmin only on the admin portal.")]
    public async Task<ApiResponse<VoterDetailsResponse>> GetById(Guid id, CancellationToken cancellationToken) =>
        ApiResponse<VoterDetailsResponse>.Ok(await voters.GetByIdAsync(id, cancellationToken));

    [HttpPost]
    [Authorize(Roles = nameof(AdminRole.SuperAdmin))]
    [EndpointSummary("Create voter")]
    [EndpointDescription("Creates a new master voter account. SuperAdmin only on the admin portal.")]
    public async Task<ApiResponse<VoterListItem>> Create(
        [FromBody] CreateVoterRequest request,
        CancellationToken cancellationToken)
    {
        var result = await voters.CreateAsync(
            request.Identifier, request.FullName, request.GroupLabel, request.Password, cancellationToken);
        return ApiResponse<VoterListItem>.Created(result);
    }

    [HttpPut("{id:guid}")]
    [Authorize(Roles = nameof(AdminRole.SuperAdmin))]
    [EndpointSummary("Update voter")]
    [EndpointDescription("Updates a master voter's identifier, full name, and group label. SuperAdmin only on the admin portal.")]
    public async Task<ApiResponse> Update(
        Guid id,
        [FromBody] UpdateVoterRequest request,
        CancellationToken cancellationToken)
    {
        await voters.UpdateAsync(id, request.Identifier, request.FullName, request.GroupLabel, cancellationToken);
        return ApiResponse.Ok("Voter updated.");
    }

    [HttpPatch("{id:guid}/reset-password")]
    [Authorize(Roles = nameof(AdminRole.SuperAdmin))]
    [EndpointSummary("Reset voter password")]
    [EndpointDescription("Resets a master voter's password and revokes all active refresh tokens for that voter. SuperAdmin only on the admin portal.")]
    public async Task<ApiResponse> ResetPassword(
        Guid id,
        [FromBody] ResetVoterPasswordRequest request,
        CancellationToken cancellationToken)
    {
        await voters.ResetPasswordAsync(id, request.NewPassword, cancellationToken);
        return ApiResponse.Ok("Voter password reset and active refresh tokens revoked.");
    }

    [HttpDelete("{id:guid}")]
    [Authorize(Roles = nameof(AdminRole.SuperAdmin))]
    [EndpointSummary("Delete voter")]
    [EndpointDescription("Soft-deletes a master voter account by ID. SuperAdmin only on the admin portal.")]
    public async Task<ApiResponse> Delete(Guid id, CancellationToken cancellationToken)
    {
        await voters.DeleteAsync(id, cancellationToken);
        return ApiResponse.Ok("Voter deleted.");
    }

    [HttpPost("import")]
    [Authorize(Roles = nameof(AdminRole.SuperAdmin))]
    [Consumes("multipart/form-data")]
    [EndpointSummary("Import master voters via CSV")]
    [EndpointDescription("Bulk imports master voter accounts from a multipart CSV upload. SuperAdmin only on the admin portal.")]
    public async Task<ApiResponse<VoterImportResult>> Import(
        IFormFile? file,
        CancellationToken cancellationToken)
    {
        var rows = VoterCsvParser.Parse(file);
        return ApiResponse<VoterImportResult>.Ok(await voters.ImportAsync(rows, cancellationToken));
    }
}

public sealed record CreateVoterRequest(string? Identifier, string? FullName, string? GroupLabel, string? Password);
public sealed record UpdateVoterRequest(string? Identifier, string? FullName, string? GroupLabel);
public sealed record ResetVoterPasswordRequest(string? NewPassword);
