using System.Net;
using HrSystem.Tests.Common;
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

        // 2027-02-01 (Mon) -> 02-17: 13 working days (Fri+Sat don't count). The (fake) policy gives 10.
        var response = await ClientAs("Employee", me).PostAsJsonAsync("/api/leaves", LeaveBody(me, "2027-02-01", "2027-02-17"), Ct);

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
        var me = FakeEmployeeDirectory.InTeam(Guid.NewGuid());
        var created = await ClientAs("Employee", me).PostAsJsonAsync("/api/leaves", LeaveBody(me, "2027-05-01", "2027-05-03"), Ct);
        Assert.Equal(HttpStatusCode.Created, created.StatusCode);
        var leave = (await created.Content.ReadFromJsonAsync<CreatedLeave>(Ct))!;

        var manager = ClientAs("Manager", FakeEmployeeDirectory.ManagerId);
        var approve = await manager.PostAsync($"/api/leaves/{leave.Id}/approve", null, Ct);
        var again = await manager.PostAsync($"/api/leaves/{leave.Id}/approve", null, Ct);

        Assert.Equal(HttpStatusCode.NoContent, approve.StatusCode);
        Assert.Equal(HttpStatusCode.Conflict, again.StatusCode); // already decided
        // Published by the OUTBOX publisher (a few seconds later), not inside the request.
        Assert.True(await Eventually.TrueAsync(() => factory.Harness.Published
            .Select<LeaveApprovedIntegrationEvent>(m => m.Context.Message.LeaveId == leave.Id).Any(), TimeSpan.FromSeconds(30)));
    }

    [Fact]
    public async Task Pending_AsManager_ShowsOnlyTheirTeam_InOneCall()
    {
        var mine = FakeEmployeeDirectory.InTeam(Guid.NewGuid());
        var other = Guid.NewGuid();
        var teamLeave = (await (await ClientAs("Employee", mine).PostAsJsonAsync("/api/leaves", LeaveBody(mine, "2027-12-06", "2027-12-07"), Ct))
            .Content.ReadFromJsonAsync<CreatedLeave>(Ct))!;
        var otherLeave = (await (await ClientAs("Employee", other).PostAsJsonAsync("/api/leaves", LeaveBody(other, "2027-12-08", "2027-12-08"), Ct))
            .Content.ReadFromJsonAsync<CreatedLeave>(Ct))!;

        var asManager = await ClientAs("Manager", FakeEmployeeDirectory.ManagerId).GetFromJsonAsync<List<CreatedLeave>>("/api/leaves/pending", Ct);
        var asAdmin = await ClientAs("Admin", Guid.NewGuid()).GetFromJsonAsync<List<CreatedLeave>>("/api/leaves/pending", Ct);
        var asEmployee = await ClientAs("Employee", mine).GetAsync("/api/leaves/pending", Ct);

        Assert.Contains(asManager!, l => l.Id == teamLeave.Id);
        Assert.DoesNotContain(asManager!, l => l.Id == otherLeave.Id);
        Assert.Contains(asAdmin!, l => l.Id == otherLeave.Id);
        Assert.Equal(HttpStatusCode.Forbidden, asEmployee.StatusCode);
    }

    [Fact]
    public async Task Approve_AsManagerOfAnotherTeam_Returns403()
    {
        var me = Guid.NewGuid(); // NOT in the test manager's team
        var leave = (await (await ClientAs("Employee", me).PostAsJsonAsync("/api/leaves", LeaveBody(me, "2027-11-01", "2027-11-02"), Ct))
            .Content.ReadFromJsonAsync<CreatedLeave>(Ct))!;

        var response = await ClientAs("Manager", FakeEmployeeDirectory.ManagerId).PostAsync($"/api/leaves/{leave.Id}/approve", null, Ct);

        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
    }
}

public class LeaveCalendarAndBalanceTests(LeaveApiFactory factory) : IClassFixture<LeaveApiFactory>
{
    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    private record CreatedLeave(Guid Id, int Days);
    private record Balance(string LeaveType, int Entitled, int Used, int Pending, int Remaining);

    private HttpClient ClientAs(string role, Guid? employeeId = null)
    {
        var client = factory.CreateClient();
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", TestJwt.Create(role, employeeId));
        return client;
    }

    private static object Body(Guid employeeId, string start, string end, string type = "Annual") =>
        new { employeeId, type, reason = "Test", startDate = start, endDate = end };

    [Fact]
    public async Task Leave_CountsOnlyWorkingDays()
    {
        var me = Guid.NewGuid();

        // 2027-05-24 (Mon) -> 05-30 (Sun): 7 days - Fri 28 - Sat 29 - holiday Tue 25 = 4 working days.
        var response = await ClientAs("Employee", me).PostAsJsonAsync("/api/leaves", Body(me, "2027-05-24", "2027-05-30"), Ct);

        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        Assert.Equal(4, (await response.Content.ReadFromJsonAsync<CreatedLeave>(Ct))!.Days);
    }

    [Fact]
    public async Task Leave_OnlyOnTheWeekend_Returns400()
    {
        var me = Guid.NewGuid();

        var response = await ClientAs("Employee", me).PostAsJsonAsync("/api/leaves", Body(me, "2027-06-04", "2027-06-05"), Ct); // Fri + Sat

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Fact]
    public async Task Balance_SubtractsApprovedAndPendingDays()
    {
        var me = FakeEmployeeDirectory.InTeam(Guid.NewGuid());
        var employee = ClientAs("Employee", me);
        var first = (await (await employee.PostAsJsonAsync("/api/leaves", Body(me, "2027-08-02", "2027-08-04"), Ct))
            .Content.ReadFromJsonAsync<CreatedLeave>(Ct))!; // Mon-Wed = 3
        await employee.PostAsJsonAsync("/api/leaves", Body(me, "2027-09-06", "2027-09-07"), Ct); // Mon-Tue = 2, stays pending
        await ClientAs("Manager", FakeEmployeeDirectory.ManagerId).PostAsync($"/api/leaves/{first.Id}/approve", null, Ct);

        var balances = await employee.GetFromJsonAsync<List<Balance>>($"/api/leaves/balance?employeeId={me}&year=2027", Ct);

        var annual = Assert.Single(balances!, b => b.LeaveType == "Annual");
        Assert.Equal(new Balance("Annual", 10, 3, 2, 5), annual);
    }

    [Fact]
    public async Task History_AndBalance_OfSomeoneElse_AsEmployee_Return403()
    {
        var employee = ClientAs("Employee", Guid.NewGuid());
        var someoneElse = Guid.NewGuid();

        Assert.Equal(HttpStatusCode.Forbidden, (await employee.GetAsync($"/api/leaves?employeeId={someoneElse}", Ct)).StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, (await employee.GetAsync($"/api/leaves/balance?employeeId={someoneElse}", Ct)).StatusCode);
    }

    [Fact]
    public async Task Cancel_SomeoneElsesLeave_Returns403()
    {
        var owner = Guid.NewGuid();
        var leave = (await (await ClientAs("Employee", owner).PostAsJsonAsync("/api/leaves", Body(owner, "2027-10-04", "2027-10-04"), Ct))
            .Content.ReadFromJsonAsync<CreatedLeave>(Ct))!;

        var response = await ClientAs("Employee", Guid.NewGuid()).PostAsync($"/api/leaves/{leave.Id}/cancel", null, Ct);

        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
    }

    [Fact]
    public async Task Calendar_ShowsLeavesHolidaysAndWeekend()
    {
        var me = Guid.NewGuid();
        await ClientAs("Employee", me).PostAsJsonAsync("/api/leaves", Body(me, "2027-05-17", "2027-05-18"), Ct);

        var json = await ClientAs("Employee", Guid.NewGuid()).GetStringAsync("/api/leaves/calendar?from=2027-05-01&to=2027-05-31", Ct);

        Assert.Contains(me.ToString(), json);
        Assert.Contains("Independence Day", json);
        Assert.Contains("Friday", json);
        Assert.DoesNotContain("\"reason\"", json); // reasons are private
    }
}
