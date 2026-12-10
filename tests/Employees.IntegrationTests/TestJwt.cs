using System.Security.Claims;
using System.Text;
using Microsoft.IdentityModel.JsonWebTokens;
using Microsoft.IdentityModel.Tokens;

namespace Employees.IntegrationTests;

// Makes real JWTs for the tests, signed with a TEST key (the API under test is configured with the same key).
// No Identity service needed: we test the API's rules, not the login.
public static class TestJwt
{
    public const string Issuer = "test-issuer";
    public const string Audience = "test-audience";
    public const string Key = "integration-tests-signing-key-long-enough-0123456789";

    public static string Create(string role, Guid? employeeId = null)
    {
        var claims = new List<Claim>
        {
            new("sub", Guid.NewGuid().ToString()),
            new("email", $"{role.ToLowerInvariant()}@test.local"),
            new("role", role)
        };
        if (employeeId is not null)
            claims.Add(new Claim("employee_id", employeeId.Value.ToString()));

        return new JsonWebTokenHandler().CreateToken(new SecurityTokenDescriptor
        {
            Issuer = Issuer,
            Audience = Audience,
            Subject = new ClaimsIdentity(claims),
            Expires = DateTime.UtcNow.AddMinutes(10),
            SigningCredentials = new SigningCredentials(new SymmetricSecurityKey(Encoding.UTF8.GetBytes(Key)), SecurityAlgorithms.HmacSha256)
        });
    }
}
