using System.Net;
using System.Net.Http.Json;

namespace Expenses.IntegrationTests;

// The generic reference-data endpoints (BuildingBlocks.ReferenceData), tested through a real service.
// Own class = own factory = own database: changing the policy here can't break the other tests.
public class ReferenceDataTests(ExpensesFactory factory) : IClassFixture<ExpensesFactory>
{
    private static CancellationToken Ct => TestContext.Current.CancellationToken;
    private record Lookup(int Id, string Name, bool IsActive, int SortOrder);
    private record Setting(string Key, string Value);

    private static object Claim(string category, decimal amount) =>
        new { category, amount, expenseDate = DateOnly.FromDateTime(DateTime.UtcNow).AddDays(-1).ToString("yyyy-MM-dd"), description = "test" };

    [Fact]
    public async Task Seed_FillsTheListsAndSettings_FromSeedFiles()
    {
        var admin = factory.ClientAs("Admin");

        var categories = await admin.GetFromJsonAsync<List<Lookup>>("/api/expenses/lookups/ExpenseCategory?all=true", Ct);
        var settings = await admin.GetFromJsonAsync<List<Setting>>("/api/expenses/settings", Ct);

        Assert.Contains(categories!, c => c.Name == "Travel" && c.IsActive);
        Assert.Contains(settings!, s => s.Key == "MaxClaimAmount" && s.Value == "10000");
    }

    [Fact]
    public async Task SwitchedOffCategory_IsRefused_UntilSwitchedOnAgain()
    {
        var admin = factory.ClientAs("Admin");
        var employee = factory.ClientAs("Employee", Guid.NewGuid());
        var meals = (await admin.GetFromJsonAsync<List<Lookup>>("/api/expenses/lookups/ExpenseCategory?all=true", Ct))!.Single(c => c.Name == "Meals");

        await admin.PutAsJsonAsync($"/api/expenses/lookups/ExpenseCategory/{meals.Id}", new { isActive = false, sortOrder = meals.SortOrder }, Ct);
        var whileOff = await employee.PostAsJsonAsync("/api/expenses", Claim("Meals", 20), Ct);
        await admin.PutAsJsonAsync($"/api/expenses/lookups/ExpenseCategory/{meals.Id}", new { isActive = true, sortOrder = meals.SortOrder }, Ct);
        var whileOn = await employee.PostAsJsonAsync("/api/expenses", Claim("Meals", 20), Ct);

        Assert.Equal(HttpStatusCode.BadRequest, whileOff.StatusCode);
        Assert.Equal(HttpStatusCode.Created, whileOn.StatusCode);
    }

    [Fact]
    public async Task ChangedSetting_AppliesImmediately_AndIsCheckedAgainstItsRange()
    {
        var admin = factory.ClientAs("Admin");
        var employee = factory.ClientAs("Employee", Guid.NewGuid());

        var outOfRange = await admin.PutAsJsonAsync("/api/expenses/settings/MaxClaimAmount", new { value = "99999999" }, Ct);
        var notANumber = await admin.PutAsJsonAsync("/api/expenses/settings/MaxClaimAmount", new { value = "lots" }, Ct);
        var lowered = await admin.PutAsJsonAsync("/api/expenses/settings/MaxClaimAmount", new { value = "50" }, Ct);
        var tooBigNow = await employee.PostAsJsonAsync("/api/expenses", Claim("Travel", 60), Ct);
        await admin.PutAsJsonAsync("/api/expenses/settings/MaxClaimAmount", new { value = "10000" }, Ct);
        var fineAgain = await employee.PostAsJsonAsync("/api/expenses", Claim("Travel", 60), Ct);

        Assert.Equal(HttpStatusCode.BadRequest, outOfRange.StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest, notANumber.StatusCode);
        Assert.Equal(HttpStatusCode.OK, lowered.StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest, tooBigNow.StatusCode);
        Assert.Equal(HttpStatusCode.Created, fineAgain.StatusCode);
    }

    [Fact]
    public async Task ChangingSettingsOrLists_AsNonAdmin_Returns403()
    {
        var manager = factory.ClientAs("Manager", Guid.NewGuid());

        var setting = await manager.PutAsJsonAsync("/api/expenses/settings/MaxClaimAmount", new { value = "50" }, Ct);
        var lookup = await manager.PostAsJsonAsync("/api/expenses/lookups/ExpenseCategory", new { name = "Parties" }, Ct);

        Assert.Equal(HttpStatusCode.Forbidden, setting.StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, lookup.StatusCode);
    }

    [Fact]
    public async Task AddedCategory_CanBeUsed_AndDuplicatesAreRefused()
    {
        var admin = factory.ClientAs("Admin");

        var added = await admin.PostAsJsonAsync("/api/expenses/lookups/ExpenseCategory", new { name = "Parking" }, Ct);
        var duplicate = await admin.PostAsJsonAsync("/api/expenses/lookups/ExpenseCategory", new { name = "Parking" }, Ct);
        var claim = await factory.ClientAs("Employee", Guid.NewGuid()).PostAsJsonAsync("/api/expenses", Claim("Parking", 8), Ct);

        Assert.Equal(HttpStatusCode.Created, added.StatusCode);
        Assert.Equal(HttpStatusCode.Conflict, duplicate.StatusCode);
        Assert.Equal(HttpStatusCode.Created, claim.StatusCode);
    }
}
