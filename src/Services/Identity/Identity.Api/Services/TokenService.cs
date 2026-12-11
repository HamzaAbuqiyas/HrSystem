using System.Security.Claims;
using System.Text;
using BuildingBlocks.Auth;
using Identity.Api.Models;
using Microsoft.IdentityModel.JsonWebTokens;
using Microsoft.IdentityModel.Tokens;

namespace Identity.Api.Services;

public record TokenResult(string AccessToken, DateTime ExpiresAtUtc);

// What login and refresh return: a short access token + a long refresh token.
public record AuthResponse(string AccessToken, DateTime ExpiresAtUtc, string RefreshToken, DateTime RefreshTokenExpiresAtUtc);

// Builds the JWT: header.payload.signature
// payload = the "claims" (who you are + your roles). Signed with the secret key, so nobody can change it.
public class TokenService(IConfiguration configuration, TimeProvider clock)
{
    public TokenResult CreateToken(ApplicationUser user, IEnumerable<string> roles)
    {
        var jwt = configuration.GetSection("Jwt");
        var expires = clock.GetUtcNow().UtcDateTime.AddMinutes(jwt.GetValue("ExpiryMinutes", 15));

        var claims = new List<Claim>
        {
            new(JwtRegisteredClaimNames.Sub, user.Id),
            new(JwtRegisteredClaimNames.Email, user.Email!),
            new(JwtRegisteredClaimNames.Jti, Guid.NewGuid().ToString())
        };
        claims.AddRange(roles.Select(role => new Claim("role", role)));
        if (user.EmployeeId is not null)
            claims.Add(new Claim(HrClaims.EmployeeId, user.EmployeeId.Value.ToString()));

        var key = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(jwt["Key"]!));

        var token = new JsonWebTokenHandler().CreateToken(new SecurityTokenDescriptor
        {
            Issuer = jwt["Issuer"],
            Audience = jwt["Audience"],
            Subject = new ClaimsIdentity(claims),
            Expires = expires,
            SigningCredentials = new SigningCredentials(key, SecurityAlgorithms.HmacSha256)
        });

        return new TokenResult(token, expires);
    }
}
