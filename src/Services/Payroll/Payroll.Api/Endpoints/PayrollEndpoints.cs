using System.Security.Claims;
using BuildingBlocks.Auth;
using Microsoft.EntityFrameworkCore;
using Payroll.Api.Calculation;
using Payroll.Api.Data;
using Payroll.Api.Models;
using Payroll.Api.Pdf;
using Refit;

namespace Payroll.Api.Endpoints;

public record RunPayrollRequest(int Year, int Month);
public record RunSummary(Guid Id, int Year, int Month, int WorkingDays, int Employees, decimal TotalGross, decimal TotalNet,
    DateTime CreatedAtUtc, string CreatedBy);
public record RunDetails(RunSummary Summary, IReadOnlyList<Payslip> Payslips);

public static class PayrollEndpoints
{
    public static void MapPayrollEndpoints(this IEndpointRouteBuilder app)
    {
        var group = app.MapGroup("/api/payroll");

        // POST /api/payroll/runs  { year, month }   (Admin)
        group.MapPost("/runs", async (RunPayrollRequest request, ClaimsPrincipal user, RunPayrollService service, CancellationToken ct) =>
        {
            try
            {
                var createdBy = user.FindFirstValue(ClaimTypes.Email) ?? user.FindFirstValue("email") ?? "unknown";
                var result = await service.RunAsync(request.Year, request.Month, createdBy, ct);

                return result.Outcome switch
                {
                    RunPayrollOutcome.InvalidMonth => Results.Problem(result.Error, statusCode: StatusCodes.Status400BadRequest),
                    RunPayrollOutcome.AlreadyExists => Results.Problem(result.Error, statusCode: StatusCodes.Status409Conflict),
                    _ => Results.Created($"/api/payroll/runs/{result.Run!.Id}", ToSummary(result.Run))
                };
            }
            catch (Exception ex) when (ex is ApiException or HttpRequestException or TimeoutException)
            {
                // Employees or Leave is down (Polly already retried): nothing was saved, try again later.
                return Results.Problem("Employees or Leave service is unavailable. Nothing was saved, please try again.",
                    statusCode: StatusCodes.Status503ServiceUnavailable);
            }
        }).RequireAuthorization(Policies.AdminOnly);

        // GET /api/payroll/runs   (Admin)
        group.MapGet("/runs", async (PayrollContext db, CancellationToken ct) =>
        {
            var runs = await db.Runs.AsNoTracking().Include(r => r.Payslips)
                .OrderByDescending(r => r.Year).ThenByDescending(r => r.Month).ToListAsync(ct);
            return Results.Ok(runs.Select(ToSummary));
        }).RequireAuthorization(Policies.AdminOnly);

        // GET /api/payroll/runs/{id}   (Admin)
        group.MapGet("/runs/{id:guid}", async (Guid id, PayrollContext db, CancellationToken ct) =>
        {
            var run = await db.Runs.AsNoTracking().Include(r => r.Payslips).FirstOrDefaultAsync(r => r.Id == id, ct);
            return run is null
                ? Results.NotFound()
                : Results.Ok(new RunDetails(ToSummary(run), run.Payslips.OrderBy(p => p.EmployeeName).ToList()));
        }).RequireAuthorization(Policies.AdminOnly);

        // GET /api/payroll/payslips/me   (any employee: their own payslips)
        group.MapGet("/payslips/me", async (ClaimsPrincipal user, PayrollContext db, CancellationToken ct) =>
        {
            if (!Guid.TryParse(user.FindFirstValue(HrClaims.EmployeeId), out var me))
                return Results.Ok(Array.Empty<Payslip>()); // e.g. the admin account is not an employee

            return Results.Ok(await db.Payslips.AsNoTracking().Where(p => p.EmployeeId == me)
                .OrderByDescending(p => p.Year).ThenByDescending(p => p.Month).ToListAsync(ct));
        });

        // GET /api/payroll/payslips/{id}/pdf   (the owner or an admin)
        group.MapGet("/payslips/{id:guid}/pdf", async (Guid id, ClaimsPrincipal user, PayrollContext db, CancellationToken ct) =>
        {
            var payslip = await db.Payslips.AsNoTracking().FirstOrDefaultAsync(p => p.Id == id, ct);
            if (payslip is null)
                return Results.NotFound();

            var isOwner = user.FindFirstValue(HrClaims.EmployeeId) == payslip.EmployeeId.ToString();
            if (!isOwner && !user.IsInRole(Roles.Admin))
                return Results.Forbid();

            var fileName = $"payslip-{payslip.Year}-{payslip.Month:00}-{payslip.EmployeeName.Replace(' ', '-')}.pdf";
            return Results.File(PayslipPdf.Generate(payslip), "application/pdf", fileName);
        });
    }

    private static RunSummary ToSummary(PayrollRun r) => new(r.Id, r.Year, r.Month, r.WorkingDays, r.Payslips.Count,
        r.Payslips.Sum(p => p.GrossPay), r.Payslips.Sum(p => p.NetPay), r.CreatedAtUtc, r.CreatedBy);
}
