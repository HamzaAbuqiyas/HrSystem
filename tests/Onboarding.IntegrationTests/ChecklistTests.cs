using System.Net;
using System.Net.Http.Json;
using BuildingBlocks.Messaging.Events;
using HrSystem.Tests.Common;

namespace Onboarding.IntegrationTests;

public class ChecklistTests(OnboardingFactory factory) : IClassFixture<OnboardingFactory>
{
    private static CancellationToken Ct => TestContext.Current.CancellationToken;
    private record Task_(Guid Id, string Title, string Owner, DateTime? DoneAtUtc);
    private record Checklist(Guid Id, Guid EmployeeId, string Kind, DateTime? CompletedAtUtc, int Progress, List<Task_> Tasks);
    private record Template(Guid Id, string Kind, string Title);

    // "Employees hired someone": the event the Employees service would publish through RabbitMQ.
    private async Task<EmployeeCreatedIntegrationEvent> HireAsync(Guid employeeId)
    {
        var message = new EmployeeCreatedIntegrationEvent(employeeId, "New", "Hire", "new.hire@test.local", Guid.NewGuid());
        await factory.Harness.Bus.Publish(message, Ct);
        await MyChecklistAsync(employeeId); // waits until the consumer created it
        return message;
    }

    private Task<List<Checklist>> MineAsync(Guid employeeId) =>
        factory.ClientAs("Employee", employeeId).GetFromJsonAsync<List<Checklist>>("/api/onboarding/mine", Ct)!;

    private async Task<Checklist> MyChecklistAsync(Guid employeeId) =>
        Assert.Single(await Eventually.GetAsync(() => MineAsync(employeeId), list => list.Count > 0));

    [Fact]
    public async Task EmployeeCreated_CreatesAnOnboardingChecklist_FromTheTemplates()
    {
        var me = Guid.NewGuid();
        await HireAsync(me);

        var checklist = await MyChecklistAsync(me);
        var templates = await factory.ClientAs("Admin").GetFromJsonAsync<List<Template>>("/api/onboarding/templates", Ct);

        Assert.Equal("Onboarding", checklist.Kind);
        Assert.Equal(templates!.Count(t => t.Kind == "Onboarding"), checklist.Tasks.Count); // seeded from seed/reference/onboarding-templates.json
        Assert.Equal(0, checklist.Progress);
    }

    [Fact]
    public async Task SameEventTwice_CreatesOneChecklist()
    {
        var me = Guid.NewGuid();
        var message = await HireAsync(me);

        await factory.Harness.Bus.Publish(message, Ct); // RabbitMQ delivers "at least once": a duplicate is normal
        // Wait until BOTH deliveries were handled. (Not Harness.InactivityTask: once the harness counts as "inactive",
        // later Consumed.Any(...) checks in other tests stop waiting and fail.)
        Assert.True(await Eventually.TrueAsync(() =>
            factory.Harness.Consumed.Select<EmployeeCreatedIntegrationEvent>(m => m.Context.Message.Id == message.Id).Count() >= 2));

        var mine = await factory.ClientAs("Employee", me).GetFromJsonAsync<List<Checklist>>("/api/onboarding/mine", Ct);
        Assert.Single(mine!);
    }

    [Fact]
    public async Task EmployeeDeactivated_CreatesAnOffboardingChecklist()
    {
        var leaver = Guid.NewGuid();
        var message = new EmployeeDeactivatedIntegrationEvent(leaver, "Leaving Person");
        await factory.Harness.Bus.Publish(message, Ct);

        Assert.Equal("Offboarding", (await MyChecklistAsync(leaver)).Kind);
    }

    [Fact]
    public async Task Employee_CanTickOnlyTheirOwnEmployeeTasks()
    {
        var me = Guid.NewGuid();
        await HireAsync(me);
        var checklist = await MyChecklistAsync(me);
        var myTask = checklist.Tasks.First(t => t.Owner == "Employee");
        var itTask = checklist.Tasks.First(t => t.Owner == "IT");

        var own = await factory.ClientAs("Employee", me).PostAsync($"/api/onboarding/tasks/{myTask.Id}/toggle", null, Ct);
        var notMine = await factory.ClientAs("Employee", me).PostAsync($"/api/onboarding/tasks/{itTask.Id}/toggle", null, Ct);
        var someoneElse = await factory.ClientAs("Employee", Guid.NewGuid()).PostAsync($"/api/onboarding/tasks/{myTask.Id}/toggle", null, Ct);
        var manager = await factory.ClientAs("Manager", Guid.NewGuid()).PostAsync($"/api/onboarding/tasks/{itTask.Id}/toggle", null, Ct);

        Assert.Equal(HttpStatusCode.OK, own.StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, notMine.StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, someoneElse.StatusCode);
        Assert.Equal(HttpStatusCode.OK, manager.StatusCode);
    }

    [Fact]
    public async Task TickingTheLastTask_CompletesTheChecklist_AndPublishesChecklistCompleted()
    {
        var me = Guid.NewGuid();
        await HireAsync(me);
        var checklist = await MyChecklistAsync(me);
        var hr = factory.ClientAs("Admin");

        foreach (var task in checklist.Tasks)
            Assert.Equal(HttpStatusCode.OK, (await hr.PostAsync($"/api/onboarding/tasks/{task.Id}/toggle", null, Ct)).StatusCode);

        var done = await MyChecklistAsync(me);
        Assert.Equal(100, done.Progress);
        Assert.NotNull(done.CompletedAtUtc);
        Assert.True(await Eventually.TrueAsync(() => factory.Harness.Published.Select<ChecklistCompletedIntegrationEvent>(m => m.Context.Message.ChecklistId == checklist.Id).Any()));
    }

    [Fact]
    public async Task Template_WithAnOffsetOutOfRange_Returns400()
    {
        var response = await factory.ClientAs("Admin").PostAsJsonAsync("/api/onboarding/templates",
            new { kind = "Onboarding", title = "Way too late", owner = "HR", dueOffsetDays = 400 }, Ct);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }
}
