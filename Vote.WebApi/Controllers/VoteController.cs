using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Vote.Application.Abstraction.Common.Context;
using Vote.Application.Abstraction.Services;
using Vote.Application.UseCases.Votes.Common;
using Vote.WebApi.Common;
using Vote.WebApi.Common.Models;

namespace Vote.WebApi.Controllers;

[Route("api/votes")]
[ApiController]
[RequirePortal(PortalType.Voter)]
[Authorize]
public sealed class VoteController(IVotingService voting, IRequestContext requestContext) : ControllerBase
{
    [HttpGet("status")]
    [EndpointSummary("Get voter voting status")]
    [EndpointDescription("Checks whether the authenticated voter has already cast a vote in the current election resolved from the voter subdomain.")]
    public async Task<ApiResponse<VoteStatusResponse>> GetStatus(CancellationToken cancellationToken)
    {
        var status = await voting.GetStatusAsync(requestContext.CurrentElectionId, VoterId, cancellationToken);
        return ApiResponse<VoteStatusResponse>.Ok(status);
    }

    [HttpPost]
    [EndpointSummary("Submit vote")]
    [EndpointDescription("Casts an anonymous vote for a candidate in the current election resolved from the voter subdomain. Voter portal only.")]
    public async Task<ApiResponse<VoteReceipt>> Submit(
        [FromBody] SubmitVoteRequest request,
        CancellationToken cancellationToken)
    {
        var result = await voting.SubmitAsync(
            requestContext.CurrentElectionId, VoterId, request.CandidateId, cancellationToken);
        return ApiResponse<VoteReceipt>.Ok(result);
    }

    private Guid VoterId => Guid.TryParse(User.FindFirstValue(ClaimTypes.Sid), out var id)
        ? id
        : throw new UnauthorizedAccessException("Invalid voter identity.");
}

public sealed record SubmitVoteRequest(Guid CandidateId);
