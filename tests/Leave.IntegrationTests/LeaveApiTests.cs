using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using BuildingBlocks.Messaging.Events;


namespace Leave.IntegrationTests;

public class LeaveApiTests(LeaveApiFactory factory) : IClassFixture<LeaveApiFactory>
{
    private record CreatedLeave(Guid Id); // we only need the id from the response

    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    private HttpClient ClientAs(string role, Guid? employeeId = null)
    {
        var client = factory.CreateClient();
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", TestJwt.Create(role, employeeId));
        return client;
    }

    private static object LeaveBody(Guid employeeId, string start, string end, string type = "Annual") =>
        new { employeeId, type, reason = "Family trip", startDate = start, endDate = end };

    [Fact]
    public async Task RequestLeave_ForSomeoneElse_AsEmployee_Returns403()
    {
        var me = Guid.NewGuid();

        var response = await ClientAs("Employee", me).PostAsJsonAsync("/api/leaves", LeaveBody(Guid.NewGuid(), "2027-01-10", "2027-01-11"), Ct);

        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
    }

    [Fact]
    public async Task RequestLeave_MoreDaysThanTheEntitlement_Returns400()
    {
        var me = Guid.NewGuid();

        // 11 days, the (fake) policy gives 10.
        var response = await ClientAs("Employee", me).PostAsJsonAsync("/api/leaves", LeaveBody(me, "2027-02-01", "2027-02-11"), Ct);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.Contains("Not enough", await response.Content.ReadAsStringAsync(Ct));
    }

    [Fact]
    public async Task RequestLeave_OverlappingDates_Returns409()
    {
        var me = Guid.NewGuid();
        var client = ClientAs("Employee", me);

        var first = await client.PostAsJsonAsync("/api/leaves", LeaveBody(me, "2027-03-01", "2027-03-03"), Ct);
        var second = await client.PostAsJsonAsync("/api/leaves", LeaveBody(me, "2027-03-03", "2027-03-04"), Ct);

        Assert.Equal(HttpStatusCode.Created, first.StatusCode);
        Assert.Equal(HttpStatusCode.Conflict, second.StatusCode);
    }

    [Fact]
    public async Task Approve_AsEmployee_Returns403()
    {
        var me = Guid.NewGuid();
        var employee = ClientAs("Employee", me);
        var leave = await (await employee.PostAsJsonAsync("/api/leaves", LeaveBody(me, "2027-04-01", "2027-04-02"), Ct))
            .Content.ReadFromJsonAsync<CreatedLeave>(Ct);

        var response = await employee.PostAsync($"/api/leaves/{leave!.Id}/approve", null, Ct);

        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
    }

    [Fact]
    public async Task RequestThenApprove_AsManager_Returns204_AndPublishesLeaveApproved()
    {
        var me = Guid.NewGuid();
        var created = await ClientAs("Employee", me).PostAsJsonAsync("/api/leaves", LeaveBody(me, "2027-05-01", "2027-05-03"), Ct);
        Assert.Equal(HttpStatusCode.Created, created.StatusCode);
        var leave = (await created.Content.ReadFromJsonAsync<CreatedLeave>(Ct))!;

        var manager = ClientAs("Manager");
        var approve = await manager.PostAsync($"/api/leaves/{leave.Id}/approve", null, Ct);
        var again = await manager.PostAsync($"/api/leaves/{leave.Id}/approve", null, Ct);

        Assert.Equal(HttpStatusCode.NoContent, approve.StatusCode);
        Assert.Equal(HttpStatusCode.Conflict, again.StatusCode); // already decided
        Assert.True(await factory.Harness.Published.Any<LeaveApprovedIntegrationEvent>(m => m.Context.Message.LeaveId == leave.Id, Ct));
    }
}
