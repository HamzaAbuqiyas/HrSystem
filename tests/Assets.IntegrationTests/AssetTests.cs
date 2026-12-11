using System.Net;
using System.Net.Http.Json;
using BuildingBlocks.Messaging.Events;
using HrSystem.Tests.Common;

namespace Assets.IntegrationTests;

public class AssetTests(AssetsFactory factory) : IClassFixture<AssetsFactory>
{
    private static CancellationToken Ct => TestContext.Current.CancellationToken;
    private record Asset(Guid Id, string Tag, string Type, string Status, Guid? AssignedToEmployeeId);
    private record Assignment(Guid EmployeeId, DateTime? ReturnedAtUtc, string? ReturnNote);

    private HttpClient Admin => factory.ClientAs("Admin");

    private async Task<Asset> CreateAsync(string type = "Laptop")
    {
        var response = await Admin.PostAsJsonAsync("/api/assets", new { type, model = "ThinkPad T14", serialNumber = Guid.NewGuid().ToString("N")[..12] }, Ct);
        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        return (await response.Content.ReadFromJsonAsync<Asset>(Ct))!;
    }

    private Task<HttpResponseMessage> AssignAsync(Guid assetId, Guid employeeId) =>
        Admin.PostAsJsonAsync($"/api/assets/{assetId}/assign", new { employeeId, employeeName = "Test Person" }, Ct);

    [Fact]
    public async Task Create_GivesATagFromTheType()
    {
        var asset = await CreateAsync("Monitor");

        Assert.Matches(@"^MON-\d{4}$", asset.Tag);
        Assert.Equal("Available", asset.Status);
    }

    [Fact]
    public async Task Create_UnknownType_Returns400_AndDuplicateSerial_Returns409()
    {
        var unknown = await Admin.PostAsJsonAsync("/api/assets", new { type = "Spaceship", model = "X", serialNumber = "S-1" }, Ct);
        await Admin.PostAsJsonAsync("/api/assets", new { type = "Phone", model = "Pixel", serialNumber = "dup-123" }, Ct);
        var duplicate = await Admin.PostAsJsonAsync("/api/assets", new { type = "Phone", model = "Pixel", serialNumber = "DUP-123" }, Ct); // same, other case

        Assert.Equal(HttpStatusCode.BadRequest, unknown.StatusCode);
        Assert.Equal(HttpStatusCode.Conflict, duplicate.StatusCode);
    }

    // Types are admin data now: someone WILL add a short one like "TV".
    [Fact]
    public async Task Create_WithAShortTypeNameAddedByAnAdmin_Works()
    {
        await Admin.PostAsJsonAsync("/api/assets/lookups/AssetType", new { name = "TV" }, Ct);

        var asset = await CreateAsync("TV");

        Assert.StartsWith("TV", asset.Tag);
    }

    [Fact]
    public async Task AssignThenReturn_KeepsTheHistory()
    {
        var asset = await CreateAsync();
        var employee = Guid.NewGuid();

        var assign = await AssignAsync(asset.Id, employee);
        var assignAgain = await AssignAsync(asset.Id, Guid.NewGuid());
        var mine = await factory.ClientAs("Employee", employee).GetFromJsonAsync<List<Asset>>("/api/assets/mine", Ct);
        var giveBack = await Admin.PostAsJsonAsync($"/api/assets/{asset.Id}/return", new { note = "Upgrade" }, Ct);
        var history = await Admin.GetFromJsonAsync<List<Assignment>>($"/api/assets/{asset.Id}/history", Ct);

        Assert.Equal(HttpStatusCode.NoContent, assign.StatusCode);
        Assert.Equal(HttpStatusCode.Conflict, assignAgain.StatusCode);   // not available any more
        Assert.Contains(mine!, a => a.Id == asset.Id);
        Assert.Equal(HttpStatusCode.NoContent, giveBack.StatusCode);
        var entry = Assert.Single(history!);
        Assert.Equal(employee, entry.EmployeeId);
        Assert.NotNull(entry.ReturnedAtUtc);
    }

    [Fact]
    public async Task EmployeeDeactivated_ReturnsTheirEquipmentAutomatically()
    {
        var laptop = await CreateAsync();
        var phone = await CreateAsync("Phone");
        var leaver = Guid.NewGuid();
        await AssignAsync(laptop.Id, leaver);
        await AssignAsync(phone.Id, leaver);

        var message = new EmployeeDeactivatedIntegrationEvent(leaver, "Test Person");
        await factory.Harness.Bus.Publish(message, Ct);

        var mine = await Eventually.GetAsync(() => factory.ClientAs("Employee", leaver).GetFromJsonAsync<List<Asset>>("/api/assets/mine", Ct)!, list => list.Count == 0);
        var all = await Admin.GetFromJsonAsync<List<Asset>>("/api/assets", Ct);
        Assert.Empty(mine!);
        Assert.All(all!.Where(a => a.Id == laptop.Id || a.Id == phone.Id), a => Assert.Equal("Available", a.Status));
    }

    [Fact]
    public async Task ManagingAssets_AsNonAdmin_Returns403()
    {
        var response = await factory.ClientAs("Manager", Guid.NewGuid()).PostAsJsonAsync("/api/assets", new { type = "Laptop", model = "X", serialNumber = "Y" }, Ct);

        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
    }
}
