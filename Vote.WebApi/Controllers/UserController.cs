using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Vote.Application.Abstraction.Common.Context;
using Vote.Application.UseCases.User.Command;
using Vote.Application.UseCases.User.Common.Create;
using Vote.Application.UseCases.User.Common.Delete;
using Vote.Application.UseCases.User.Common.Update;
using Vote.Application.UseCases.User.Query.Get;
using Vote.Application.UseCases.User.Query.GetById;
using Vote.Domain.Enums;
using Vote.WebApi.Common;
using Vote.WebApi.Common.Models;

namespace Vote.WebApi.Controllers;

[Route("api/users")]
[ApiController]
[RequirePortal(PortalType.Admin)]
[Authorize(Roles = nameof(AdminRole.SuperAdmin))]
public class UserController(IMediator mediator) : ControllerBase
{
    [HttpGet]
    [EndpointSummary("List admin accounts")]
    [EndpointDescription("Retrieves a paginated list of admin accounts with optional username search and role filtering. SuperAdmin only on the admin portal.")]
    public async Task<ApiResponse<ICollection<UserResponse>>> GetAll(
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = 20,
        [FromQuery(Name = "limit")] int? legacyLimit = null,
        [FromQuery] string? search = null,
        [FromQuery] AdminRole? role = null,
        CancellationToken cancellationToken = default)
    {
        var result = await mediator.Send(new GetUserQuery(page, legacyLimit ?? pageSize, search, role), cancellationToken);

        return ApiResponse<ICollection<UserResponse>>.Ok(
            result.Items,
            new PaginationMeta(result.Page, result.PageSize, result.TotalCount));
    }

    [HttpGet("{id:guid}")]
    [EndpointSummary("Get admin account by ID")]
    [EndpointDescription("Retrieves a single admin account by ID. SuperAdmin only on the admin portal.")]
    public async Task<ApiResponse<UserResponse>> GetById(Guid id, CancellationToken cancellationToken)
    {
        var user = await mediator.Send(new GetUserByIdQuery(id), cancellationToken);
        return ApiResponse<UserResponse>.Ok(user);
    }

    [HttpPost]
    [EndpointSummary("Create admin account")]
    [EndpointDescription("Creates a new admin account with the Admin or SuperAdmin role. SuperAdmin only on the admin portal.")]
    public async Task<ApiResponse<UserResponse>> Create(
        [FromBody] CreateUserRequest request,
        CancellationToken cancellationToken)
    {
        var user = await mediator.Send(
            new CreateUserCommand(request.Username, request.Password, request.Role),
            cancellationToken);

        return ApiResponse<UserResponse>.Created(user);
    }

    [HttpPut("{id:guid}")]
    [EndpointSummary("Update admin account")]
    [EndpointDescription("Updates the username, password, or role of an admin account. SuperAdmin only on the admin portal.")]
    public async Task<ApiResponse<UserResponse>> Update(
        Guid id,
        [FromBody] UpdateUserRequest request,
        CancellationToken cancellationToken)
    {
        var user = await mediator.Send(
            new UpdateUserCommand(id, request.Username, request.Password, request.Role),
            cancellationToken);

        return ApiResponse<UserResponse>.Ok(user);
    }

    [HttpDelete("{id:guid}")]
    [EndpointSummary("Delete admin account")]
    [EndpointDescription("Soft-deletes an admin account by ID. SuperAdmin only on the admin portal.")]
    public async Task<ApiResponse> Delete(Guid id, CancellationToken cancellationToken)
    {
        await mediator.Send(new DeleteUserCommand(id), cancellationToken);
        return ApiResponse.Ok("User deleted.");
    }
}
