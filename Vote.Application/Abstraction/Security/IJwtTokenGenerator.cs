using Vote.Domain.Entities;

namespace Vote.Application.Abstraction.Security;

public interface IJwtTokenGenerator
{
    string GenerateAccessToken(Admin entity);
    string GenerateAccessToken(Voter entity);
    string GenerateRefreshToken();
    DateTime GetExpiration(string token);
}