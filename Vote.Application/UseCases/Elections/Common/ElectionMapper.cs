using Mapster;
using Vote.Domain.Entities;

namespace Vote.Application.UseCases.Elections.Common;

public sealed class ElectionMapper : IRegister
{
    public void Register(TypeAdapterConfig config)
    {
        config.NewConfig<Election, ElectionResponse>();
    }
}
