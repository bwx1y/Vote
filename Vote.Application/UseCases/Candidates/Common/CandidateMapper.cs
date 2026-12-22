using Mapster;
using Vote.Domain.Entities;

namespace Vote.Application.UseCases.Candidates.Common;

public sealed class CandidateMapper : IRegister
{
    public void Register(TypeAdapterConfig config)
    {
        config.NewConfig<Candidate, CandidateResponse>();
    }
}
