using Mapster;
using Vote.Domain.Entities;

namespace Vote.Application.UseCases.ElectionAdmins.Common;

public sealed class ElectionAdminMapper : IRegister
{
    public void Register(TypeAdapterConfig config)
    {
        config.NewConfig<ElectionAdmin, ElectionAdminResponse>()
            .Map(dest => dest.Username, src => src.Admin.Username)
            .Map(dest => dest.Role, src => src.Admin.Role);
    }
}
