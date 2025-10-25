using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Text;
using Microsoft.IdentityModel.Tokens;

namespace RedDiff.Api.Services;
public interface IJwtService
{
    string CreateToken(string username);
}
public class JwtService : IJwtService
{
    private readonly IConfiguration _cfg;
    public JwtService(IConfiguration cfg) { _cfg = cfg; }

    public string CreateToken(string username)
    {
        var issuer = _cfg["Jwt:Issuer"] ?? "RedDiff";
        var audience = _cfg["Jwt:Audience"] ?? "RedDiff";
        var key = Environment.GetEnvironmentVariable("JWT__KEY") ?? _cfg["Jwt:Key"] ?? "change_me";
        var signingKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(key));

        var claims = new[] { new Claim(JwtRegisteredClaimNames.Sub, username) };
        var creds = new SigningCredentials(signingKey, SecurityAlgorithms.HmacSha256);
        var token = new JwtSecurityToken(
            issuer: issuer,
            audience: audience,
            claims: claims,
            expires: DateTime.UtcNow.AddHours(8),
            signingCredentials: creds);
        return new JwtSecurityTokenHandler().WriteToken(token);
    }
}
