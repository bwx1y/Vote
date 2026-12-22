using System.Security.Claims;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Vote.Application.UseCases.Profile.Command.Update;
using Vote.Application.UseCases.Profile.Common;
using Vote.Application.UseCases.Profile.Query.Get;
using Vote.WebApi.Common.Models;

namespace Vote.WebApi.Controllers;

[Route("api/[controller]")]
[ApiController]
[Authorize]
[ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
public sealed class ProfileController(IMediator mediator) : ControllerBase
{
    [HttpGet]
    [EndpointSummary("Ambil profil akun aktif")]
    [EndpointDescription("Mengambil data profil akun admin atau voter yang sedang login berdasarkan token.")]
    public async Task<ApiResponse<ProfileResponse>> Get(CancellationToken cancellationToken)
    {
        var profile = await mediator.Send(new GetProfileQuery(AccountId, IsAdmin), cancellationToken);
        return ApiResponse<ProfileResponse>.Ok(profile);
    }

    [HttpPut]
    [EndpointSummary("Ubah profil akun aktif")]
    [EndpointDescription("Mengubah username untuk akun admin atau fullName untuk akun voter yang sedang login.")]
    public async Task<ApiResponse<ProfileResponse>> Update([FromBody] UpdateProfileRequest request, CancellationToken cancellationToken)
    {
        var command = new UpdateProfileCommand(AccountId, IsAdmin, request.Username, request.FullName);
        var profile = await mediator.Send(command, cancellationToken);
        return ApiResponse<ProfileResponse>.Ok(profile);
    }

    private Guid AccountId => Guid.TryParse(User.FindFirstValue(ClaimTypes.Sid), out var id)
        ? id
        : throw new UnauthorizedAccessException("Invalid account identity.");

    private bool IsAdmin => User.FindFirst(ClaimTypes.Role) is not null;
}
