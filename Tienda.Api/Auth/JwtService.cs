using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Text;
using Microsoft.Extensions.Options;
using Microsoft.IdentityModel.Tokens;

namespace Tienda.Api.Auth;

public sealed class JwtOptions
{
    public string Issuer { get; init; } = "";
    public string Audience { get; init; } = "";
    public string Key { get; init; } = "";
    public int ExpiresMinutes { get; init; } = 60;
}

public interface IJwtService
{
    string IssueToken(string userId, string userName, IEnumerable<Claim>? extraClaims = null);
}

public sealed class JwtService : IJwtService
{
    private readonly JwtOptions _opt;
    private readonly SigningCredentials _creds;

    public JwtService(IOptions<JwtOptions> options)
    {
        _opt = options.Value;
        var key = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(_opt.Key));
        _creds = new SigningCredentials(key, SecurityAlgorithms.HmacSha256);
    }

    public string IssueToken(string userId, string userName, IEnumerable<Claim>? extraClaims = null)
    {
        var claims = new List<Claim>
        {
            new(JwtRegisteredClaimNames.Sub, userId),
            new(JwtRegisteredClaimNames.UniqueName, userName),
            new("name", userName)
        };
        if (extraClaims is not null) claims.AddRange(extraClaims);

        var token = new JwtSecurityToken(
            issuer: _opt.Issuer,
            audience: _opt.Audience,
            claims: claims,
            notBefore: DateTime.UtcNow,
            expires: DateTime.UtcNow.AddMinutes(_opt.ExpiresMinutes),
            signingCredentials: _creds);

        return new JwtSecurityTokenHandler().WriteToken(token);
    }
}
