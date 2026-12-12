using System.Net;
using HrSystem.Tests.Common;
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
            firstName = "Lina", lastName = "Saleh", email, hireDate = "2025-01-15", departmentId = department.Id, managerId = (Guid?)null, jobTitle = "Developer", monthlySalary = 1500m
        }, Ct);

        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        var created = (await response.Content.ReadFromJsonAsync<EmployeeDto>(Ct))!;
        Assert.Equal(department.Name, created.DepartmentName);

        var reloaded = await ClientAs("Employee").GetFromJsonAsync<EmployeeDto>($"/api/employees/{created.Id}", Ct);
        Assert.Equal(email, reloaded!.Email);

        // The domain event became an integration event "sent to RabbitMQ" (the in-memory harness here).
        // The EF outbox sends it a moment AFTER the request: poll for it (the harness's own Any() gives up when idle).
        Assert.True(await Eventually.TrueAsync(() => factory.Harness.Published
            .Select<EmployeeCreatedIntegrationEvent>(m => m.Context.Message.EmployeeId == created.Id).Any(), TimeSpan.FromSeconds(30)));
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
        var body = new { firstName = "A", lastName = "B", email = $"dup.{Guid.NewGuid():N}@hrsystem.com", hireDate = "2025-01-15", departmentId = department.Id, jobTitle = "Dev", monthlySalary = 1000m };

        var first = await admin.PostAsJsonAsync("/api/employees", body, Ct);
        var second = await admin.PostAsJsonAsync("/api/employees", body, Ct);

        Assert.Equal(HttpStatusCode.Created, first.StatusCode);
        Assert.Equal(HttpStatusCode.Conflict, second.StatusCode);
    }
}

public class EmployeeProfileTests(EmployeesApiFactory factory) : IClassFixture<EmployeesApiFactory>
{
    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    private HttpClient ClientAs(string role, Guid? employeeId = null)
    {
        var client = factory.CreateClient();
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", TestJwt.Create(role, employeeId));
        return client;
    }

    private async Task<(Guid DepartmentId, EmployeeDto Boss, EmployeeDto Report)> HireBossAndReportAsync()
    {
        var admin = ClientAs("Admin");
        var department = (await (await admin.PostAsJsonAsync("/api/departments", new { name = $"Org {Guid.NewGuid():N}"[..20] }, Ct))
            .Content.ReadFromJsonAsync<DepartmentDto>(Ct))!;

        async Task<EmployeeDto> Hire(string first, Guid? managerId) =>
            (await (await admin.PostAsJsonAsync("/api/employees", new
            {
                firstName = first, lastName = "Test", email = $"{first}.{Guid.NewGuid():N}@hrsystem.com", hireDate = "2025-01-15",
                departmentId = department.Id, managerId, jobTitle = first == "Boss" ? "Team Lead" : "Developer", monthlySalary = 2500m
            }, Ct)).Content.ReadFromJsonAsync<EmployeeDto>(Ct))!;

        var boss = await Hire("Boss", null);
        var report = await Hire("Report", boss.Id);
        return (department.Id, boss, report);
    }

    [Fact]
    public async Task Salary_IsHiddenFromOtherEmployees_ButVisibleToSelfAndAdmin()
    {
        var (_, boss, report) = await HireBossAndReportAsync();

        var asColleague = await ClientAs("Employee", Guid.NewGuid()).GetFromJsonAsync<EmployeeDto>($"/api/employees/{report.Id}", Ct);
        var asSelf = await ClientAs("Employee", report.Id).GetFromJsonAsync<EmployeeDto>($"/api/employees/{report.Id}", Ct);
        var asAdmin = await ClientAs("Admin").GetFromJsonAsync<EmployeeDto>($"/api/employees/{report.Id}", Ct);

        Assert.Null(asColleague!.MonthlySalary);
        Assert.Equal(2500m, asSelf!.MonthlySalary);
        Assert.Equal(2500m, asAdmin!.MonthlySalary);
        Assert.Equal("Developer", asColleague.JobTitle);
    }

    [Fact]
    public async Task OrgChart_LoadsOneLevelAtATime()
    {
        var (_, boss, report) = await HireBossAndReportAsync();
        var client = ClientAs("Employee");

        var top = await client.GetFromJsonAsync<List<OrgChartNode>>("/api/employees/org-chart", Ct);
        var bossTeam = await client.GetFromJsonAsync<List<OrgChartNode>>($"/api/employees/org-chart?managerId={boss.Id}", Ct);

        var bossNode = Assert.Single(top!, n => n.Id == boss.Id);
        Assert.Equal(1, bossNode.ReportCount);                     // the UI shows "+ 1 report" without loading it
        Assert.DoesNotContain(top!, n => n.Id == report.Id);         // reports are NOT in the top level
        Assert.Equal(report.Id, Assert.Single(bossTeam!).Id);        // ...they come when the boss is opened
    }

    [Fact]
    public async Task ManagerIdFilter_ReturnsOnlyTheDirectReports()
    {
        var (_, boss, report) = await HireBossAndReportAsync();

        var team = await ClientAs("Manager").GetFromJsonAsync<List<EmployeeDto>>($"/api/employees?managerId={boss.Id}", Ct);

        Assert.Equal(report.Id, Assert.Single(team!).Id);
    }

    [Fact]
    public async Task Page_SearchesInTheDatabase_AndCapsThePageSize()
    {
        var (departmentId, boss, _) = await HireBossAndReportAsync();
        var client = ClientAs("Employee");

        var byDepartment = await client.GetFromJsonAsync<PagedResult<EmployeeDto>>($"/api/employees/page?departmentId={departmentId}&page=1&pageSize=1", Ct);
        var bySearch = await client.GetFromJsonAsync<PagedResult<EmployeeDto>>($"/api/employees/page?search={Uri.EscapeDataString(boss.Email)}", Ct);
        var greedy = await client.GetFromJsonAsync<PagedResult<EmployeeDto>>("/api/employees/page?pageSize=100000", Ct);

        Assert.Equal(2, byDepartment!.Total);                        // boss + report...
        Assert.Single(byDepartment.Items);                           // ...but only one row on a page of 1
        Assert.Equal(boss.Id, Assert.Single(bySearch!.Items).Id);
        Assert.Equal(100, greedy!.PageSize);                         // a client can't ask for "everything"
    }

    [Fact]
    public async Task Lookup_ReturnsJustThoseNames_AndRefusesTooManyIds()
    {
        var (_, boss, report) = await HireBossAndReportAsync();
        var client = ClientAs("Employee");

        var names = await (await client.PostAsJsonAsync("/api/employees/lookup", new { ids = new[] { boss.Id, report.Id, Guid.NewGuid() } }, Ct))
            .Content.ReadFromJsonAsync<List<EmployeeNameDto>>(Ct);
        var tooMany = await client.PostAsJsonAsync("/api/employees/lookup", new { ids = Enumerable.Range(0, 501).Select(_ => Guid.NewGuid()) }, Ct);

        Assert.Equal(2, names!.Count);                               // the unknown id is simply not there
        Assert.Equal(HttpStatusCode.BadRequest, tooMany.StatusCode);
    }

    [Fact]
    public async Task Celebrations_ShowsAnAnniversaryInTheNextTwoWeeks()
    {
        var admin = ClientAs("Admin");
        var department = (await (await admin.PostAsJsonAsync("/api/departments", new { name = $"Cel {Guid.NewGuid():N}"[..20] }, Ct))
            .Content.ReadFromJsonAsync<DepartmentDto>(Ct))!;
        var hireDate = DateOnly.FromDateTime(DateTime.UtcNow).AddYears(-3).AddDays(3);   // 3 years with us, in 3 days
        var veteran = (await (await admin.PostAsJsonAsync("/api/employees", new
        {
            firstName = "Veteran", lastName = "Test", email = $"vet.{Guid.NewGuid():N}@hrsystem.com", hireDate = hireDate.ToString("yyyy-MM-dd"),
            departmentId = department.Id, managerId = (Guid?)null, jobTitle = "Developer", monthlySalary = 2500m
        }, Ct)).Content.ReadFromJsonAsync<EmployeeDto>(Ct))!;

        var result = await ClientAs("Employee").GetFromJsonAsync<CelebrationsDto>("/api/employees/celebrations", Ct);

        var item = Assert.Single(result!.Items, c => c.EmployeeId == veteran.Id);
        Assert.Equal("Anniversary", item.Kind);
        Assert.Equal(3, item.Years);
    }
}

public class PerformanceReviewTests(EmployeesApiFactory factory) : IClassFixture<EmployeesApiFactory>
{
    private static CancellationToken Ct => TestContext.Current.CancellationToken;
    private record Review(Guid Id, Guid EmployeeId, string Status, int? Rating, string ReviewerName);

    private HttpClient ClientAs(string role, Guid? employeeId = null)
    {
        var client = factory.CreateClient();
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", TestJwt.Create(role, employeeId));
        return client;
    }

    // Boss manages Report.
    private async Task<(EmployeeDto Boss, EmployeeDto Report)> HireAsync()
    {
        var admin = ClientAs("Admin");
        var department = (await (await admin.PostAsJsonAsync("/api/departments", new { name = $"Rev {Guid.NewGuid():N}"[..20] }, Ct))
            .Content.ReadFromJsonAsync<DepartmentDto>(Ct))!;
        async Task<EmployeeDto> Hire(string first, Guid? managerId) =>
            (await (await admin.PostAsJsonAsync("/api/employees", new
            {
                firstName = first, lastName = "Test", email = $"{first}.{Guid.NewGuid():N}@hrsystem.com", hireDate = "2025-01-15",
                departmentId = department.Id, managerId, jobTitle = "Dev", monthlySalary = 1000m
            }, Ct)).Content.ReadFromJsonAsync<EmployeeDto>(Ct))!;
        var boss = await Hire("Boss", null);
        return (boss, await Hire("Report", boss.Id));
    }

    [Fact]
    public async Task FullFlow_ManagerWrites_EmployeeSeesItOnlyAfterSubmit_ThenAcknowledges()
    {
        var (boss, report) = await HireAsync();
        var manager = ClientAs("Manager", boss.Id);
        var employee = ClientAs("Employee", report.Id);

        var start = await manager.PostAsJsonAsync("/api/reviews", new { employeeId = report.Id, year = 2026, quarter = 4 }, Ct);
        Assert.Equal(HttpStatusCode.Created, start.StatusCode);
        var review = (await start.Content.ReadFromJsonAsync<Review>(Ct))!;
        Assert.Equal("Boss Test", review.ReviewerName);

        Assert.Equal(HttpStatusCode.NotFound, (await employee.GetAsync($"/api/reviews/{review.Id}", Ct)).StatusCode); // draft = invisible

        await manager.PutAsJsonAsync($"/api/reviews/{review.Id}", new { rating = 4, strengths = "Ships on time", improvements = "", goals = "" }, Ct);
        Assert.Equal(HttpStatusCode.NoContent, (await manager.PostAsync($"/api/reviews/{review.Id}/submit", null, Ct)).StatusCode);

        var mine = await employee.GetFromJsonAsync<List<Review>>("/api/reviews/mine", Ct);
        Assert.Equal(4, Assert.Single(mine!).Rating);

        Assert.Equal(HttpStatusCode.Forbidden,
            (await manager.PostAsJsonAsync($"/api/reviews/{review.Id}/acknowledge", new { comment = "" }, Ct)).StatusCode);
        Assert.Equal(HttpStatusCode.NoContent,
            (await employee.PostAsJsonAsync($"/api/reviews/{review.Id}/acknowledge", new { comment = "Thanks" }, Ct)).StatusCode);
    }

    [Fact]
    public async Task AnotherManager_CannotReviewSomeoneElsesReport()
    {
        var (_, report) = await HireAsync();

        var response = await ClientAs("Manager", Guid.NewGuid())
            .PostAsJsonAsync("/api/reviews", new { employeeId = report.Id, year = 2026, quarter = 3 }, Ct);

        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
    }

    [Fact]
    public async Task SameQuarterTwice_Returns409()
    {
        var (boss, report) = await HireAsync();
        var manager = ClientAs("Manager", boss.Id);
        await manager.PostAsJsonAsync("/api/reviews", new { employeeId = report.Id, year = 2026, quarter = 2 }, Ct);

        var again = await manager.PostAsJsonAsync("/api/reviews", new { employeeId = report.Id, year = 2026, quarter = 2 }, Ct);

        Assert.Equal(HttpStatusCode.Conflict, again.StatusCode);
    }
}

public class EmployeeDocumentTests(EmployeesApiFactory factory) : IClassFixture<EmployeesApiFactory>
{
    private static CancellationToken Ct => TestContext.Current.CancellationToken;
    private record Document(Guid Id, string FileName, string ContentType, long SizeBytes);

    private HttpClient ClientAs(string role, Guid? employeeId = null)
    {
        var client = factory.CreateClient();
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", TestJwt.Create(role, employeeId));
        return client;
    }

    private async Task<EmployeeDto> HireAsync()
    {
        var admin = ClientAs("Admin");
        var department = (await (await admin.PostAsJsonAsync("/api/departments", new { name = $"Doc {Guid.NewGuid():N}"[..20] }, Ct))
            .Content.ReadFromJsonAsync<DepartmentDto>(Ct))!;
        return (await (await admin.PostAsJsonAsync("/api/employees", new
        {
            firstName = "Doc", lastName = "Owner", email = $"doc.{Guid.NewGuid():N}@hrsystem.com", hireDate = "2025-01-15",
            departmentId = department.Id, jobTitle = "Dev", monthlySalary = 1000m
        }, Ct)).Content.ReadFromJsonAsync<EmployeeDto>(Ct))!;
    }

    private static MultipartFormDataContent Form(byte[] bytes, string fileName, string category = "Contract") => new()
    {
        { new ByteArrayContent(bytes), "file", fileName },
        { new StringContent(category), "category" }
    };

    [Fact]
    public async Task Upload_RealPdf_ThenDownloadTheSameBytes()
    {
        var owner = await HireAsync();
        var me = ClientAs("Employee", owner.Id);
        var pdf = "%PDF-1.7\n% test document\n"u8.ToArray();

        var upload = await me.PostAsync($"/api/employees/{owner.Id}/documents", Form(pdf, "../../contract.pdf"), Ct);

        Assert.Equal(HttpStatusCode.Created, upload.StatusCode);
        var doc = (await upload.Content.ReadFromJsonAsync<Document>(Ct))!;
        Assert.Equal("contract.pdf", doc.FileName); // the "../../" trick is removed
        Assert.Equal(pdf, await me.GetByteArrayAsync($"/api/employees/{owner.Id}/documents/{doc.Id}", Ct));
    }

    [Fact]
    public async Task Upload_ExeRenamedToPdf_Returns400()
    {
        var owner = await HireAsync();
        var exe = new byte[] { 0x4D, 0x5A, 0x90, 0x00, 0x03 }; // "MZ" = a Windows program

        var upload = await ClientAs("Employee", owner.Id).PostAsync($"/api/employees/{owner.Id}/documents", Form(exe, "cv.pdf"), Ct);

        Assert.Equal(HttpStatusCode.BadRequest, upload.StatusCode);
    }

    [Fact]
    public async Task OtherEmployee_CannotListOrUpload_AndOnlyAdminDeletes()
    {
        var owner = await HireAsync();
        var stranger = ClientAs("Employee", Guid.NewGuid());
        var doc = (await (await ClientAs("Employee", owner.Id).PostAsync($"/api/employees/{owner.Id}/documents",
            Form("%PDF-1.4"u8.ToArray(), "id.pdf", "IdDocument"), Ct)).Content.ReadFromJsonAsync<Document>(Ct))!;

        Assert.Equal(HttpStatusCode.Forbidden, (await stranger.GetAsync($"/api/employees/{owner.Id}/documents", Ct)).StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, (await stranger.GetAsync($"/api/employees/{owner.Id}/documents/{doc.Id}", Ct)).StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, (await ClientAs("Employee", owner.Id).DeleteAsync($"/api/employees/{owner.Id}/documents/{doc.Id}", Ct)).StatusCode);
        Assert.Equal(HttpStatusCode.NoContent, (await ClientAs("Admin").DeleteAsync($"/api/employees/{owner.Id}/documents/{doc.Id}", Ct)).StatusCode);
    }
}
