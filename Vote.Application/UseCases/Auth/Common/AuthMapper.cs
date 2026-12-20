using Mapster;
using Vote.Application.UseCases.Auth.Login;
using Vote.Domain.Entities;

namespace Vote.Application.UseCases.Auth.Common;

public class AuthMapper: IRegister
{
    public void Register(TypeAdapterConfig config)
    {
        config.NewConfig<LoginRequest, LoginCommand>();
        
        config.NewConfig<Admin, AuthResponse>()
            .Map(from => from.Identifier, to => to.Username);
        
        config.NewConfig<Voter, AuthResponse>();
    }
}