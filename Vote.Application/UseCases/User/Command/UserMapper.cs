using Mapster;
using Vote.Domain.Entities;

namespace Vote.Application.UseCases.User.Command;

public sealed class UserMapper : IRegister
{
    public void Register(TypeAdapterConfig config)
    {
        config.NewConfig<Admin, UserResponse>();
    }
}
