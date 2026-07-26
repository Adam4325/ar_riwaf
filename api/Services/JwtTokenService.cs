using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Text;
using AlRiwaf.Data.Entities;
using Microsoft.IdentityModel.Tokens;

namespace AlRiwaf.Api.Services;

public class JwtTokenService(IConfiguration config)
{
    public (string Token, DateTime ExpiresAt) CreateAdminToken(User user)
    {
        var claims = new List<Claim>
        {
            new(ClaimTypes.NameIdentifier, user.Id.ToString()),
            new(ClaimTypes.Name, user.Username),
            new(ClaimTypes.GivenName, user.NamaLengkap),
            new("user_type", "admin"),
            new("level_akses", user.LevelAkses)
        };
        return CreateToken(claims);
    }

    public (string Token, DateTime ExpiresAt) CreateAppToken(AppUser user, int? shopId, string? shopStatus)
    {
        var claims = new List<Claim>
        {
            new(ClaimTypes.NameIdentifier, user.Id.ToString()),
            new(ClaimTypes.Name, user.Username),
            new(ClaimTypes.GivenName, user.NamaLengkap),
            new("user_type", "app"),
            new("role", user.Role)
        };
        if (shopId.HasValue)
            claims.Add(new Claim("shop_id", shopId.Value.ToString()));
        if (!string.IsNullOrWhiteSpace(shopStatus))
            claims.Add(new Claim("shop_status", shopStatus));

        return CreateToken(claims);
    }

    private (string Token, DateTime ExpiresAt) CreateToken(IEnumerable<Claim> claims)
    {
        var expireMinutes = int.TryParse(config["Jwt:ExpireMinutes"], out var m) ? m : 1440;
        var expires = DateTime.UtcNow.AddMinutes(expireMinutes);
        var key = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(config["Jwt:Key"]!));
        var creds = new SigningCredentials(key, SecurityAlgorithms.HmacSha256);
        var token = new JwtSecurityToken(
            issuer: config["Jwt:Issuer"],
            audience: config["Jwt:Audience"],
            claims: claims,
            expires: expires,
            signingCredentials: creds);
        return (new JwtSecurityTokenHandler().WriteToken(token), expires);
    }
}
