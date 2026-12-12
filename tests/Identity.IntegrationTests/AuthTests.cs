using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text;
using System.Text.Json;
using Identity.Api.Models;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.WebUtilities;
using Microsoft.Extensions.DependencyInjection;

namespace Identity.IntegrationTests;

// Login, refresh-token rotation, admin-only endpoints and the password reset flow, against a real database.
public class AuthTests(IdentityApiFactory factory) : IClassFixture<IdentityApiFactory>
{
    private sealed record Tokens(string AccessToken, DateTime ExpiresAtUtc, string RefreshToken, DateTime RefreshTokenExpiresAtUtc);
    private sealed record Me(string Id, string Email, string? EmployeeId, string[] Roles);

    private static CancellationToken Ct => TestContext.Current.CancellationToken;
    private const string Password = "Employee#2026";

    private Task<HttpResponseMessage> LoginAsync(string email, string password) =>
        factory.CreateClient().PostAsJsonAsync("/api/auth/login", new { email, password }, Ct);

    private async Task<Tokens> LoginOkAsync(string email, string password)
    {
        var response = await LoginAsync(email, password);
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        return (await response.Content.ReadFromJsonAsync<Tokens>(Ct))!;
    }

    private HttpClient ClientWith(string accessToken)
    {
        var client = factory.CreateClient();
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", accessToken);
        return client;
    }

    // A new login through the real admin endpoint (each test gets its own user: no test depends on another).
    private async Task<(string Email, Guid EmployeeId)> RegisterEmployeeAsync()
    {
        var admin = await LoginOkAsync(IdentityApiFactory.AdminEmail, IdentityApiFactory.AdminPassword);
        var email = $"user-{Guid.NewGuid():N}@test.local";
        var employeeId = Guid.NewGuid();
        var response = await ClientWith(admin.AccessToken).PostAsJsonAsync("/api/auth/register", new { email, password = Password, employeeId }, Ct);
        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        return (email, employeeId);
    }

    private Task<HttpResponseMessage> RefreshAsync(string refreshToken) =>
        factory.CreateClient().PostAsJsonAsync("/api/auth/refresh", new { refreshToken }, Ct);

    [Fact]
    public async Task Login_RightPassword_TokenCarriesRolesAndEmployeeId()
    {
        var (email, employeeId) = await RegisterEmployeeAsync();

        var tokens = await LoginOkAsync(email, Password);
        var me = await ClientWith(tokens.AccessToken).GetFromJsonAsync<Me>("/api/auth/me", Ct);

        Assert.Equal(email, me!.Email);
        Assert.Equal(employeeId.ToString(), me.EmployeeId);
        Assert.Equal(["Employee"], me.Roles);
        Assert.False(string.IsNullOrEmpty(tokens.RefreshToken));
    }

    [Fact]
    public async Task Login_WrongPasswordAndUnknownEmail_GetTheSameAnswer()
    {
        var (email, _) = await RegisterEmployeeAsync();

        var wrongPassword = await LoginAsync(email, "Wrong#Password1");
        var unknownEmail = await LoginAsync("nobody@test.local", Password);

        // Same status AND same body: an attacker can't tell which emails have an account.
        Assert.Equal(HttpStatusCode.Unauthorized, wrongPassword.StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, unknownEmail.StatusCode);
        Assert.Equal(await wrongPassword.Content.ReadAsStringAsync(Ct), await unknownEmail.Content.ReadAsStringAsync(Ct));
    }

    [Fact]
    public async Task Login_FiveWrongPasswords_LocksTheAccount_EvenForTheRightPassword()
    {
        var (email, _) = await RegisterEmployeeAsync();

        for (var i = 0; i < 5; i++)
            Assert.Equal(HttpStatusCode.Unauthorized, (await LoginAsync(email, "Wrong#Password1")).StatusCode);

        Assert.Equal(HttpStatusCode.Unauthorized, (await LoginAsync(email, Password)).StatusCode);
    }

    [Fact]
    public async Task Refresh_GivesNewTokens_AndTheOldRefreshTokenWorksOnlyOnce()
    {
        var (email, _) = await RegisterEmployeeAsync();
        var first = await LoginOkAsync(email, Password);

        var refreshed = await RefreshAsync(first.RefreshToken);
        Assert.Equal(HttpStatusCode.OK, refreshed.StatusCode);
        var second = (await refreshed.Content.ReadFromJsonAsync<Tokens>(Ct))!;
        Assert.NotEqual(first.RefreshToken, second.RefreshToken);

        Assert.Equal(HttpStatusCode.Unauthorized, (await RefreshAsync(first.RefreshToken)).StatusCode);
    }

    [Fact]
    public async Task Refresh_ReusingAnOldToken_LogsTheUserOutEverywhere()
    {
        var (email, _) = await RegisterEmployeeAsync();
        var first = await LoginOkAsync(email, Password);
        var second = (await (await RefreshAsync(first.RefreshToken)).Content.ReadFromJsonAsync<Tokens>(Ct))!;

        // Someone replays the OLD token (it was stolen): reuse detected -> every token of this user is revoked,
        // so even the newest one (which the real user holds) stops working.
        Assert.Equal(HttpStatusCode.Unauthorized, (await RefreshAsync(first.RefreshToken)).StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, (await RefreshAsync(second.RefreshToken)).StatusCode);
    }

    [Fact]
    public async Task Logout_RevokesThatRefreshToken()
    {
        var (email, _) = await RegisterEmployeeAsync();
        var tokens = await LoginOkAsync(email, Password);

        var logout = await factory.CreateClient().PostAsJsonAsync("/api/auth/logout", new { refreshToken = tokens.RefreshToken }, Ct);

        Assert.Equal(HttpStatusCode.NoContent, logout.StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, (await RefreshAsync(tokens.RefreshToken)).StatusCode);
    }

    [Fact]
    public async Task Register_IsAdminOnly()
    {
        var (email, _) = await RegisterEmployeeAsync();
        var employee = await LoginOkAsync(email, Password);
        var body = new { email = $"x-{Guid.NewGuid():N}@test.local", password = Password, employeeId = (Guid?)null };

        var anonymous = await factory.CreateClient().PostAsJsonAsync("/api/auth/register", body, Ct);
        var asEmployee = await ClientWith(employee.AccessToken).PostAsJsonAsync("/api/auth/register", body, Ct);

        Assert.Equal(HttpStatusCode.Unauthorized, anonymous.StatusCode);   // who are you?
        Assert.Equal(HttpStatusCode.Forbidden, asEmployee.StatusCode);     // you are not allowed
    }

    [Fact]
    public async Task AssignRole_Manager_ShowsUpAtTheNextRefresh()
    {
        var (email, _) = await RegisterEmployeeAsync();
        var tokens = await LoginOkAsync(email, Password);
        var admin = await LoginOkAsync(IdentityApiFactory.AdminEmail, IdentityApiFactory.AdminPassword);
        var userId = (await ClientWith(tokens.AccessToken).GetFromJsonAsync<Me>("/api/auth/me", Ct))!.Id;

        var assign = await ClientWith(admin.AccessToken).PostAsJsonAsync($"/api/auth/users/{userId}/roles", new { role = "Manager" }, Ct);
        Assert.Equal(HttpStatusCode.NoContent, assign.StatusCode);

        var refreshed = (await (await RefreshAsync(tokens.RefreshToken)).Content.ReadFromJsonAsync<Tokens>(Ct))!;
        var me = await ClientWith(refreshed.AccessToken).GetFromJsonAsync<Me>("/api/auth/me", Ct);
        Assert.Contains("Manager", me!.Roles);
    }

    [Fact]
    public async Task ForgotPassword_KnownAndUnknownEmail_GetTheSameAnswer()
    {
        var (email, _) = await RegisterEmployeeAsync();
        var client = factory.CreateClient();

        var known = await client.PostAsJsonAsync("/api/auth/forgot-password", new { email }, Ct);
        var unknown = await client.PostAsJsonAsync("/api/auth/forgot-password", new { email = "nobody@test.local" }, Ct);

        Assert.Equal(HttpStatusCode.Accepted, known.StatusCode);
        Assert.Equal(HttpStatusCode.Accepted, unknown.StatusCode);
        Assert.Equal(await known.Content.ReadAsStringAsync(Ct), await unknown.Content.ReadAsStringAsync(Ct));
    }

    // The emailed link carries an Identity token, Base64Url-encoded. The test makes one the same way the mailer does.
    private async Task<string> ResetTokenForAsync(string email)
    {
        using var scope = factory.Services.CreateScope();
        var users = scope.ServiceProvider.GetRequiredService<UserManager<ApplicationUser>>();
        var token = await users.GeneratePasswordResetTokenAsync((await users.FindByEmailAsync(email))!);
        return WebEncoders.Base64UrlEncode(Encoding.UTF8.GetBytes(token));
    }

    [Fact]
    public async Task ResetPassword_ValidLink_ChangesPassword_LogsOutEverywhere_AndWorksOnlyOnce()
    {
        var (email, _) = await RegisterEmployeeAsync();
        var oldSession = await LoginOkAsync(email, Password);
        var token = await ResetTokenForAsync(email);
        const string newPassword = "Brand#New2026";
        var client = factory.CreateClient();

        var reset = await client.PostAsJsonAsync("/api/auth/reset-password", new { email, token, newPassword }, Ct);
        Assert.Equal(HttpStatusCode.NoContent, reset.StatusCode);

        Assert.Equal(HttpStatusCode.Unauthorized, (await LoginAsync(email, Password)).StatusCode);   // old password: gone
        await LoginOkAsync(email, newPassword);                                                      // new one works
        Assert.Equal(HttpStatusCode.Unauthorized, (await RefreshAsync(oldSession.RefreshToken)).StatusCode); // other devices logged out

        // Same link again: the password change gave the user a new security stamp, so the old token is dead.
        var again = await client.PostAsJsonAsync("/api/auth/reset-password", new { email, token, newPassword = "Another#2026" }, Ct);
        Assert.Equal(HttpStatusCode.BadRequest, again.StatusCode);
    }

    [Fact]
    public async Task ResetPassword_UnknownEmail_GetsTheSameAnswerAsABadToken()
    {
        var (email, _) = await RegisterEmployeeAsync();
        var client = factory.CreateClient();

        var badToken = await client.PostAsJsonAsync("/api/auth/reset-password", new { email, token = "bm90LWEtdG9rZW4", newPassword = "Brand#New2026" }, Ct);
        var unknownEmail = await client.PostAsJsonAsync("/api/auth/reset-password", new { email = "nobody@test.local", token = "bm90LWEtdG9rZW4", newPassword = "Brand#New2026" }, Ct);

        Assert.Equal(HttpStatusCode.BadRequest, badToken.StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest, unknownEmail.StatusCode);
        Assert.Equal(Detail(await badToken.Content.ReadAsStringAsync(Ct)), Detail(await unknownEmail.Content.ReadAsStringAsync(Ct)));
    }

    private static string? Detail(string problemJson) => JsonDocument.Parse(problemJson).RootElement.GetProperty("detail").GetString();
}
