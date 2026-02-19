using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using Microsoft.Extensions.Options;
using Microsoft.IdentityModel.Tokens;
using System.Text;

namespace OrderService.Api.Auth;

public  class JwtOptions
{
    public string Issuer { get; init; } = "OrderService";
    public string Audience { get; init; } = "WarehouseClients";
    public string SigningKey { get; init; } = "";
}
/*
  
JwtOptions holds issuer/audience/signing key.
JwtTokenService.CreateToken(JwtUser user) creates JWT with claims: ClaimTypes.Name, customer_id, ClaimTypes.Role
Used by /auth/token.
 
 * */
public  class JwtTokenService(IOptions<JwtOptions> opts)
{
    public string CreateToken(JwtUser user)
    {
        var o = opts.Value;
        var key = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(o.SigningKey));
        var creds = new SigningCredentials(key, SecurityAlgorithms.HmacSha256);




        var claims = new List<Claim>
        {
            new(ClaimTypes.Name, user.Username),
            new("customer_id", user.CustomerId),
            new(ClaimTypes.Role, user.Role)
        };

        var token = new JwtSecurityToken(
            issuer: o.Issuer,
            audience: o.Audience,
            claims: claims,
            expires: DateTime.UtcNow.AddHours(8),
            signingCredentials: creds);

        return new JwtSecurityTokenHandler().WriteToken(token);
    }
}
