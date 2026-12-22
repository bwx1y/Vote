using Mapster;
using Vote.Domain.Entities;

namespace Vote.Application.UseCases.Profile.Common;

public sealed class ProfileMapper : IRegister
{
    public void Register(TypeAdapterConfig config)
    {
        config.NewConfig<Admin, ProfileResponse>()
            .Map(dest => dest.Identifier, src => src.Username)
            .Map(dest => dest.UserType, src => "Admin");

        config.NewConfig<Voter, ProfileResponse>()
            .Map(dest => dest.UserType, src => "Voter");
    }
}
