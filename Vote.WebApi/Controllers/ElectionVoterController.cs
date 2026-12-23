using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Vote.Application.Abstraction.Common.Context;
using Vote.Application.Abstraction.Services;
using Vote.Application.UseCases.ElectionVoters.Common;
using Vote.Application.UseCases.Voters.Common;
using Vote.Domain.Enums;
using Vote.WebApi.Common;
using Vote.WebApi.Common.Models;

namespace Vote.WebApi.Controllers;

[Route("api/elections/{electionId:guid}/voters")]
[ApiController]
[RequirePortal(PortalType.Admin)]
[Authorize(Roles = $"{nameof(AdminRole.Admin)},{nameof(AdminRole.SuperAdmin)}")]
public sealed class ElectionVoterController(IElectionVoterManagementService voters) : ControllerBase
{
    [HttpGet]
    [EndpointSummary("List election voters (DPT)")]
    [EndpointDescription("Retrieves a paginated list of voters registered in an election with optional search and groupLabel filtering. Admin must be assigned; SuperAdmin can access any election.")]
    public async Task<ApiResponse<IReadOnlyCollection<ElectionVoterListItem>>> GetAll(
        Guid electionId,
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = 20,
        [FromQuery] string? search = null,
        [FromQuery] string? groupLabel = null,
        CancellationToken cancellationToken = default)
    {
        var result = await voters.GetVotersAsync(
            electionId, page, pageSize, search, groupLabel, AccountId, IsSuperAdmin, cancellationToken);
        return ApiResponse<IReadOnlyCollection<ElectionVoterListItem>>.Ok(
            result.Items,
            new PaginationMeta(result.Page, result.PageSize, result.TotalCount));
    }

    [HttpPost]
    [EndpointSummary("Assign voters to election")]
    [EndpointDescription("Assigns one or more voter IDs to an election's voter list (DPT). Admin must be assigned; SuperAdmin can manage any election.")]
    public async Task<ApiResponse<ElectionVoterAssignmentResult>> Add(
        Guid electionId,
        [FromBody] AddElectionVotersRequest request,
        CancellationToken cancellationToken)
    {
        if (request.VoterIds is null)
            throw new ArgumentException("voterIds is required.");

        var result = await voters.AddAsync(electionId, request.VoterIds, AccountId, IsSuperAdmin, cancellationToken);
        return ApiResponse<ElectionVoterAssignmentResult>.Ok(result);
    }

    [HttpPost("assign-group")]
    [EndpointSummary("Assign voter group to election")]
    [EndpointDescription("Assigns all master voters matching a groupLabel to an election's voter list (DPT). Admin must be assigned; SuperAdmin can manage any election.")]
    public async Task<ApiResponse<ElectionVoterAssignmentResult>> AssignGroup(
        Guid electionId,
        [FromBody] AssignVoterGroupRequest request,
        CancellationToken cancellationToken)
    {
        var result = await voters.AssignGroupAsync(electionId, request.GroupLabel, AccountId, IsSuperAdmin, cancellationToken);
        return ApiResponse<ElectionVoterAssignmentResult>.Ok(result);
    }

    [HttpPost("import")]
    [Consumes("multipart/form-data")]
    [EndpointSummary("Import voters into election DPT via CSV")]
    [EndpointDescription("Uploads a CSV file to create or match master voters and assign them to the election's voter list (DPT). Admin must be assigned; SuperAdmin can manage any election.")]
    public async Task<ApiResponse<ElectionVoterImportResult>> Import(
        Guid electionId,
        IFormFile? file,
        CancellationToken cancellationToken)
    {
        var rows = VoterCsvParser.Parse(file);
        var result = await voters.ImportAsync(electionId, rows, AccountId, IsSuperAdmin, cancellationToken);
        return ApiResponse<ElectionVoterImportResult>.Ok(result);
    }

    [HttpDelete("{voterId:guid}")]
    [EndpointSummary("Remove voter from election DPT")]
    [EndpointDescription("Removes a voter from an election's voter list (DPT) without deleting the master voter record. Admin must be assigned; SuperAdmin can manage any election.")]
    public async Task<ApiResponse> Remove(Guid electionId, Guid voterId, CancellationToken cancellationToken)
    {
        await voters.RemoveAsync(electionId, voterId, AccountId, IsSuperAdmin, cancellationToken);
        return ApiResponse.Ok("Voter removed from election.");
    }

    private bool IsSuperAdmin => User.IsInRole(nameof(AdminRole.SuperAdmin));

    private Guid AccountId => Guid.TryParse(User.FindFirstValue(ClaimTypes.Sid), out var id)
        ? id
        : throw new UnauthorizedAccessException("Invalid account identity.");
}

public sealed record AddElectionVotersRequest(IReadOnlyCollection<Guid>? VoterIds);
public sealed record AssignVoterGroupRequest(string? GroupLabel);
