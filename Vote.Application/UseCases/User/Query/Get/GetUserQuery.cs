using MapsterMapper;
using MediatR;
using Vote.Application.Abstraction.Persistence.Repository;
using Vote.Application.UseCases.User.Command;
using Vote.Domain.Enums;

namespace Vote.Application.UseCases.User.Query.Get;

public sealed record GetUserQuery(int Page, int Limit, string? Search, AdminRole? Role)
    : IRequest<(ICollection<UserResponse> Items, bool HasNextPage, int Page, int PageSize)>;

public sealed class GetUserQueryHandler(IAdminRepository adminRepository, IMapper mapper)
    : IRequestHandler<GetUserQuery, (ICollection<UserResponse> Items, bool HasNextPage, int Page, int PageSize)>
{
    public async Task<(ICollection<UserResponse> Items, bool HasNextPage, int Page, int PageSize)> Handle(
        GetUserQuery request,
        CancellationToken cancellationToken)
    {
        var page = Math.Max(1, request.Page);
        var size = Math.Clamp(request.Limit, 1, 100);

        var result = await adminRepository.FindAll(page, request.Search, request.Role, size, cancellationToken);

        return (mapper.Map<ICollection<UserResponse>>(result.Items), result.HasNextPage, page, size);
    }
}
