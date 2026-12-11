using System.Net;
using System.Net.Http.Json;
using BuildingBlocks.Messaging.Events;
using HrSystem.Tests.Common;

namespace Expenses.IntegrationTests;

public class ExpenseClaimTests(ExpensesFactory factory) : IClassFixture<ExpensesFactory>
{
    private static CancellationToken Ct => TestContext.Current.CancellationToken;
    private static string Yesterday => DateOnly.FromDateTime(DateTime.UtcNow).AddDays(-1).ToString("yyyy-MM-dd");
    private record Claim(Guid Id, Guid EmployeeId, string Status);

    private static object Body(string category = "Travel", decimal amount = 120.5m, string? date = null, string description = "Taxi to the client") =>
        new { category, amount, expenseDate = date ?? Yesterday, description };

    private async Task<Claim> SubmitAsync(Guid employeeId)
    {
        var response = await factory.ClientAs("Employee", employeeId).PostAsJsonAsync("/api/expenses", Body(), Ct);
        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        return (await response.Content.ReadFromJsonAsync<Claim>(Ct))!;
    }

    [Fact]
    public async Task Submit_ValidClaim_Returns201_AndShowsInMine()
    {
        var me = Guid.NewGuid();
        var claim = await SubmitAsync(me);

        var mine = await factory.ClientAs("Employee", me).GetFromJsonAsync<List<Claim>>("/api/expenses/mine", Ct);

        Assert.Equal("Submitted", claim.Status);
        Assert.Contains(mine!, c => c.Id == claim.Id);
    }

    // The policy comes from the seeded reference data: categories (seed/reference/expenses.json), MaxClaimAmount 10000, ClaimWindowDays 90.
    [Theory]
    [InlineData("Spaceship", 100, -1)]      // not a category
    [InlineData("Travel", 10001, -1)]       // above MaxClaimAmount
    [InlineData("Travel", 0, -1)]           // nothing to pay back
    [InlineData("Travel", 100, -91)]        // older than ClaimWindowDays
    [InlineData("Travel", 100, 1)]          // in the future
    public async Task Submit_BreakingThePolicy_Returns400(string category, decimal amount, int daysFromToday)
    {
        var date = DateOnly.FromDateTime(DateTime.UtcNow).AddDays(daysFromToday).ToString("yyyy-MM-dd");

        var response = await factory.ClientAs("Employee", Guid.NewGuid()).PostAsJsonAsync("/api/expenses", Body(category, amount, date), Ct);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Fact]
    public async Task Approve_ByTheirManager_Returns204_AndPublishesTheDecision()
    {
        var claim = await SubmitAsync(FakeEmployeeDirectory.InTeam(Guid.NewGuid()));

        var response = await factory.ClientAs("Manager", FakeEmployeeDirectory.ManagerId).PostAsync($"/api/expenses/{claim.Id}/approve", null, Ct);
        var again = await factory.ClientAs("Manager", FakeEmployeeDirectory.ManagerId).PostAsync($"/api/expenses/{claim.Id}/approve", null, Ct);

        Assert.Equal(HttpStatusCode.NoContent, response.StatusCode);
        Assert.Equal(HttpStatusCode.Conflict, again.StatusCode);   // already decided
        // Saved in the EF outbox with the claim, then delivered: proves the outbox is wired.
        Assert.True(await Eventually.TrueAsync(() => factory.Harness.Published.Select<ExpenseClaimDecidedIntegrationEvent>(m => m.Context.Message.ClaimId == claim.Id).Any()));
    }

    [Fact]
    public async Task Approve_ByAManagerOfAnotherTeam_Returns403()
    {
        var claim = await SubmitAsync(Guid.NewGuid()); // not in the test manager's team

        var response = await factory.ClientAs("Manager", FakeEmployeeDirectory.ManagerId).PostAsync($"/api/expenses/{claim.Id}/approve", null, Ct);

        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
    }

    [Fact]
    public async Task Approve_OwnClaim_Returns403_EvenForAnAdmin()
    {
        var adminEmployeeId = Guid.NewGuid();
        var claim = await SubmitAsync(adminEmployeeId);

        var response = await factory.ClientAs("Admin", adminEmployeeId).PostAsync($"/api/expenses/{claim.Id}/approve", null, Ct);

        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
    }

    [Fact]
    public async Task List_AsManager_ShowsOnlyTheirTeam()
    {
        var teamClaim = await SubmitAsync(FakeEmployeeDirectory.InTeam(Guid.NewGuid()));
        var otherClaim = await SubmitAsync(Guid.NewGuid());

        var list = await factory.ClientAs("Manager", FakeEmployeeDirectory.ManagerId).GetFromJsonAsync<List<Claim>>("/api/expenses", Ct);

        Assert.Contains(list!, c => c.Id == teamClaim.Id);
        Assert.DoesNotContain(list!, c => c.Id == otherClaim.Id);
    }

    [Fact]
    public async Task ExpensesReimbursed_FromPayroll_MarksApprovedClaimsAsPaid()
    {
        var me = FakeEmployeeDirectory.InTeam(Guid.NewGuid());
        var claim = await SubmitAsync(me);
        await factory.ClientAs("Admin", Guid.NewGuid()).PostAsync($"/api/expenses/{claim.Id}/approve", null, Ct);

        var message = new ExpensesReimbursedIntegrationEvent(Guid.NewGuid(), 2026, 12, [claim.Id]);
        await factory.Harness.Bus.Publish(message, Ct);
        await factory.Harness.Bus.Publish(message, Ct); // the same message twice: must still be fine (idempotent)

        var mine = await Eventually.GetAsync(() => factory.ClientAs("Employee", me).GetFromJsonAsync<List<Claim>>("/api/expenses/mine", Ct)!,
            list => list.Single(c => c.Id == claim.Id).Status == "Paid");
        Assert.Equal("Paid", mine.Single(c => c.Id == claim.Id).Status);
    }
}
