using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using BuildingBlocks.Messaging.Events;
using Employees.Application.Departments;
using Employees.Application.Employees;

namespace Employees.IntegrationTests;

// One factory (one SQL Server container) shared by all the tests in this class.
public class EmployeesApiTests(EmployeesApiFactory factory) : IClassFixture<EmployeesApiFactory>
{
    private HttpClient ClientAs(string? role)
    {
        var client = factory.CreateClient();
        if (role is not null)
            client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", TestJwt.Create(role));
        return client;
    }

    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    private async Task<DepartmentDto> CreateDepartmentAsync(HttpClient admin)
    {
        var response = await admin.PostAsJsonAsync("/api/departments", new { name = $"Dept {Guid.NewGuid():N}"[..20] }, Ct);
        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        return (await response.Content.ReadFromJsonAsync<DepartmentDto>(Ct))!;
    }

    [Fact]
    public async Task Health_IsAnonymous_AndHealthy()
    {
        var response = await ClientAs(null).GetAsync("/health", Ct);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
    }

    [Fact]
    public async Task GetEmployees_WithoutToken_Returns401()
    {
        var response = await ClientAs(null).GetAsync("/api/employees", Ct);

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Fact]
    public async Task CreateDepartment_AsEmployee_Returns403()
    {
        var response = await ClientAs("Employee").PostAsJsonAsync("/api/departments", new { name = "Nope" }, Ct);

        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
    }

    [Fact]
    public async Task CreateEmployee_AsAdmin_Returns201_SavesIt_AndPublishesEmployeeCreated()
    {
        var admin = ClientAs("Admin");
        var department = await CreateDepartmentAsync(admin);
        var email = $"lina.{Guid.NewGuid():N}@hrsystem.com";

        var response = await admin.PostAsJsonAsync("/api/employees", new
        {
            firstName = "Lina", lastName = "Saleh", email, hireDate = "2025-01-15", departmentId = department.Id, managerId = (Guid?)null
        }, Ct);

        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        var created = (await response.Content.ReadFromJsonAsync<EmployeeDto>(Ct))!;
        Assert.Equal(department.Name, created.DepartmentName);

        var reloaded = await ClientAs("Employee").GetFromJsonAsync<EmployeeDto>($"/api/employees/{created.Id}", Ct);
        Assert.Equal(email, reloaded!.Email);

        // The domain event became an integration event "sent to RabbitMQ" (the in-memory harness here).
        Assert.True(await factory.Harness.Published.Any<EmployeeCreatedIntegrationEvent>(
            m => m.Context.Message.EmployeeId == created.Id, Ct));
    }

    [Fact]
    public async Task CreateEmployee_EmptyFirstName_Returns400ValidationProblem()
    {
        var admin = ClientAs("Admin");
        var department = await CreateDepartmentAsync(admin);

        var response = await admin.PostAsJsonAsync("/api/employees", new
        {
            firstName = "", lastName = "Saleh", email = "x@hrsystem.com", hireDate = "2025-01-15", departmentId = department.Id
        }, Ct);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.Contains("Validation failed", await response.Content.ReadAsStringAsync(Ct));
    }

    [Fact]
    public async Task CreateEmployee_DuplicateEmail_IsRejected()
    {
        var admin = ClientAs("Admin");
        var department = await CreateDepartmentAsync(admin);
        var body = new { firstName = "A", lastName = "B", email = $"dup.{Guid.NewGuid():N}@hrsystem.com", hireDate = "2025-01-15", departmentId = department.Id };

        var first = await admin.PostAsJsonAsync("/api/employees", body, Ct);
        var second = await admin.PostAsJsonAsync("/api/employees", body, Ct);

        Assert.Equal(HttpStatusCode.Created, first.StatusCode);
        Assert.Equal(HttpStatusCode.Conflict, second.StatusCode);
    }
}
