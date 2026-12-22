using Mapster;
using Vote.Domain.Entities;

namespace Vote.Application.UseCases.Auth.Common;

public sealed class AuthMapper : IRegister
{
    public void Register(TypeAdapterConfig config)
    {
        config.NewConfig<Admin, AuthResponse>()
            .Map(from => from.Identifier, to => to.Username)
            .Map(from => from.UserType, to => "Admin");

        config.NewConfig<Voter, AuthResponse>()
            .Map(from => from.UserType, to => "Voter");
    }
}
