using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Text;
using Microsoft.IdentityModel.Tokens;

namespace OrderService.Tests.Infrastructure;

public static class JwtTestTokens
{
    public static string CreateToken(string role, string? customerId = null)
    {
        var claims = new List<Claim>
        {
            new Claim(ClaimTypes.Name, "test-user"),
            new Claim(ClaimTypes.Role, role)
        };

      
        
        if (!string.IsNullOrEmpty(customerId))
            claims.Add(new Claim("customer_id", customerId));

        var key = new SymmetricSecurityKey(
            Encoding.UTF8.GetBytes(TestOrderServiceFactory.TestSigningKey)
        );




        var creds = new SigningCredentials(key, SecurityAlgorithms.HmacSha256);

        var token = new JwtSecurityToken(
            issuer: TestOrderServiceFactory.TestIssuer,
            audience: TestOrderServiceFactory.TestAudience,
            claims: claims,
            expires: DateTime.UtcNow.AddHours(1),
            signingCredentials: creds
        );

        return new JwtSecurityTokenHandler().WriteToken(token);
    }
}