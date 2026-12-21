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

[Route("api/[controller]")]
[ApiController]
[RequirePortal(PortalType.Admin)]
[Authorize(Roles = nameof(AdminRole.SuperAdmin))]
public class UserController(IMediator mediator) : ControllerBase
{
    [HttpGet]
    public async Task<ApiResponse<ICollection<UserResponse>>> GetAll(
        [FromQuery] int page = 1,
        [FromQuery] int limit = 10,
        [FromQuery] string? search = null,
        [FromQuery] AdminRole? role = null,
        CancellationToken cancellationToken = default)
    {
        var result = await mediator.Send(new GetUserQuery(page, limit, search, role), cancellationToken);

        return ApiResponse<ICollection<UserResponse>>.Ok(
            result.Items,
            new PaginationMeta(result.Page, result.PageSize, result.HasNextPage));
    }

    [HttpGet("{id:guid}")]
    public async Task<ApiResponse<UserResponse>> GetById(Guid id, CancellationToken cancellationToken)
    {
        var user = await mediator.Send(new GetUserByIdQuery(id), cancellationToken);
        return ApiResponse<UserResponse>.Ok(user);
    }

    [HttpPost]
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
    public async Task<ApiResponse> Delete(Guid id, CancellationToken cancellationToken)
    {
        await mediator.Send(new DeleteUserCommand(id), cancellationToken);
        return ApiResponse.Ok("User deleted.");
    }
}
