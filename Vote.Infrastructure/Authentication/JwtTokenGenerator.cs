using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Security.Cryptography;
using System.Text;
using Microsoft.Extensions.Options;
using Microsoft.IdentityModel.Tokens;
using Vote.Application.Abstraction.Security;
using Vote.Domain.Entities;

namespace Vote.Infrastructure.Authentication;

public sealed class JwtTokenGenerator(IOptions<JwtSetting> options) : IJwtTokenGenerator
{
    private readonly JwtSetting _jwtSettings = options.Value;

    private string GenerateAccessToken(List<Claim> claims)
    {
        var key = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(_jwtSettings.SecretKey));
        var credential = new SigningCredentials(key, SecurityAlgorithms.HmacSha256);

        var token = new JwtSecurityToken(
            issuer: _jwtSettings.Issuer,
            audience: _jwtSettings.Audience,
            expires: DateTime.UtcNow.AddMinutes(_jwtSettings.AccessTokenExpirationMinutes),
            claims: claims,
            signingCredentials: credential);

        return new JwtSecurityTokenHandler().WriteToken(token);
    }

    public string GenerateAccessToken(Admin entity)
    {
        List<Claim> claims = new List<Claim>
        {
            new (ClaimTypes.Sid, entity.Id.ToString()),
            new (ClaimTypes.Role, entity.Role.ToString()),
        };
        return GenerateAccessToken(claims);
    }

    public string GenerateAccessToken(Voter entity)
    {
        List<Claim> claims = new List<Claim>
        {
            new (ClaimTypes.Sid, entity.Id.ToString())
        };
        return GenerateAccessToken(claims);
    }

    public string GenerateRefreshToken()
    {
        return Convert.ToBase64String(RandomNumberGenerator.GetBytes(64));
    }

    public DateTime GetExpiration(string token)
    {
        return new JwtSecurityTokenHandler().ReadJwtToken(token).ValidTo;
    }
}