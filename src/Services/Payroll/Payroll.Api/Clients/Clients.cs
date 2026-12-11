using Refit;

namespace Payroll.Api.Clients;

// Refit clients for the services Payroll needs (REST, through their internal Docker names).
public interface IEmployeesApi
{
    [Get("/api/employees")]
    Task<List<EmployeeInfo>> GetEmployeesAsync(CancellationToken cancellationToken = default);
}

public interface ILeaveApi
{
    [Get("/api/leaves/payroll-summary")]
    Task<LeavePayrollSummary> GetPayrollSummaryAsync(int year, int month, CancellationToken cancellationToken = default);
}

// Only the fields we use (other JSON fields are ignored).
public record EmployeeInfo(Guid Id, string FirstName, string LastName, string Email, string JobTitle,
    string DepartmentName, DateOnly HireDate, decimal? MonthlySalary);

public record LeavePayrollSummary(int Year, int Month, int WorkingDays, List<UnpaidDays> Unpaid);
public record UnpaidDays(Guid EmployeeId, int Days);

// TOKEN PROPAGATION: Payroll calls the other services "as the admin who clicked the button".
// It copies the caller's "Authorization: Bearer ..." header to the outgoing request.
public class ForwardTokenHandler(IHttpContextAccessor httpContextAccessor) : DelegatingHandler
{
    protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
    {
        var header = httpContextAccessor.HttpContext?.Request.Headers.Authorization.ToString();
        if (!string.IsNullOrEmpty(header))
            request.Headers.TryAddWithoutValidation("Authorization", header);

        return base.SendAsync(request, cancellationToken);
    }
}

public interface IExpensesApi
{
    [Get("/api/expenses/payroll")]
    Task<List<EmployeeReimbursement>> GetReimbursementsAsync(int year, int month, CancellationToken cancellationToken = default);
}

public record EmployeeReimbursement(Guid EmployeeId, decimal Total, List<Guid> ClaimIds);
