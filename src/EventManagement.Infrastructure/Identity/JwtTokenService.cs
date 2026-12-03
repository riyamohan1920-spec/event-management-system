using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Text;
using Microsoft.Extensions.Options;
using Microsoft.IdentityModel.Tokens;

namespace EventManagement.Infrastructure.Identity;

public class JwtSettings
{
    public const string Section = "Jwt";
    public string Issuer { get; set; } = "EventManagement";
    public string Audience { get; set; } = "EventManagement.Client";
    /// <summary>Signing key (min 32 chars). Never commit a real value - use user-secrets / Azure App Settings.</summary>
    public string Key { get; set; } = "";
    public int ExpiryMinutes { get; set; } = 60;
}

public interface IJwtTokenService
{
    (string Token, DateTime ExpiresUtc) CreateToken(ApplicationUser user, IEnumerable<string> roles);
}

public class JwtTokenService(IOptions<JwtSettings> options) : IJwtTokenService
{
    private readonly JwtSettings _s = options.Value;

    public (string Token, DateTime ExpiresUtc) CreateToken(ApplicationUser user, IEnumerable<string> roles)
    {
        // Short claim names on purpose: the API sets MapInboundClaims=false, RoleClaimType="role", NameClaimType="name".
        var claims = new List<Claim>
        {
            new("sub", user.Id),
            new("email", user.Email ?? ""),
            new("name", user.FullName),
            new("jti", Guid.NewGuid().ToString())
        };
        claims.AddRange(roles.Select(r => new Claim("role", r)));

        var key = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(_s.Key));
        var expires = DateTime.UtcNow.AddMinutes(_s.ExpiryMinutes);
        var token = new JwtSecurityToken(_s.Issuer, _s.Audience, claims, expires: expires,
            signingCredentials: new SigningCredentials(key, SecurityAlgorithms.HmacSha256));
        return (new JwtSecurityTokenHandler().WriteToken(token), expires);
    }
}
