using System.Security.Claims;
using BuildingBlocks.Auth;
using BuildingBlocks.Http;
using BuildingBlocks.Messaging.Events;
using BuildingBlocks.ReferenceData;
using Expenses.Api.Data;
using Expenses.Api.Models;
using MassTransit;
using Microsoft.EntityFrameworkCore;

namespace Expenses.Api.Endpoints;

public record SubmitClaimRequest(string Category, decimal Amount, DateOnly ExpenseDate, string Description);
public record RejectRequest(string? Reason);
public record EmployeeReimbursement(Guid EmployeeId, decimal Total, IReadOnlyList<Guid> ClaimIds);

public static class ExpenseEndpoints
{
    public const string CategoryList = "ExpenseCategory";

    public static void MapExpenseEndpoints(this IEndpointRouteBuilder app)
    {
        var api = app.MapGroup("/api/expenses");

        // POST /api/expenses   (an employee submits their own claim)
        api.MapPost("/", async (SubmitClaimRequest r, ClaimsPrincipal user, ExpensesContext db, CancellationToken ct) =>
        {
            if (user.EmployeeId() is not { } me) return Results.Problem("Only employees can submit claims.", statusCode: 403);
            // The expense POLICY is data: categories and limits come from the database (admin Settings).
            if (!await db.IsActiveLookupAsync(CategoryList, r.Category, ct)) return Results.BadRequest($"'{r.Category}' is not an expense category.");
            var maxAmount = await db.NumberSettingAsync("MaxClaimAmount", ct);
            if (r.Amount <= 0 || r.Amount > maxAmount) return Results.BadRequest($"The amount must be between 0.01 and {maxAmount:N0}.");
            if (string.IsNullOrWhiteSpace(r.Description) || r.Description.Length > 500) return Results.BadRequest("A description is required (500 characters max).");
            var today = DateOnly.FromDateTime(DateTime.UtcNow);
            var window = (int)await db.NumberSettingAsync("ClaimWindowDays", ct);
            if (r.ExpenseDate > today || r.ExpenseDate < today.AddDays(-window)) return Results.BadRequest($"The expense must be from the last {window} days.");

            var claim = new ExpenseClaim
            {
                Id = Guid.NewGuid(), EmployeeId = me, EmployeeEmail = user.Email(), Category = r.Category, Amount = Math.Round(r.Amount, 2),
                ExpenseDate = r.ExpenseDate, Description = r.Description.Trim(), CreatedAtUtc = DateTime.UtcNow
            };
            db.Claims.Add(claim);
            await db.SaveChangesAsync(ct);
            return Results.Created($"/api/expenses/{claim.Id}", claim);
        });

        api.MapGet("/mine", async (ClaimsPrincipal user, ExpensesContext db, CancellationToken ct) =>
            user.EmployeeId() is { } me
                ? Results.Ok(await db.Claims.AsNoTracking().Where(c => c.EmployeeId == me).OrderByDescending(c => c.CreatedAtUtc).ToListAsync(ct))
                : Results.Ok(Array.Empty<ExpenseClaim>()));

        // Admins: every claim. Managers: only their direct reports' claims (asked to the Employees service).
        api.MapGet("/", async (ExpenseStatus? status, ClaimsPrincipal user, ExpensesContext db, IEmployeeDirectory directory, CancellationToken ct) =>
        {
            var query = db.Claims.AsNoTracking();
            if (!user.IsInRole(Roles.Admin))
            {
                var team = user.EmployeeId() is { } me ? await directory.GetDirectReportsAsync(me, ct) : new HashSet<Guid>();
                var ids = team.ToList(); // a plain list: EF Core turns it into "IN (...)"
                query = query.Where(c => ids.Contains(c.EmployeeId));
            }
            if (status is not null) query = query.Where(c => c.Status == status);
            return Results.Ok(await query.OrderByDescending(c => c.CreatedAtUtc).Take(200).ToListAsync(ct));
        }).RequireAuthorization(Policies.ManagerOrAdmin);

        api.MapPost("/{id:guid}/approve", (Guid id, ClaimsPrincipal user, ExpensesContext db, IEmployeeDirectory directory, IPublishEndpoint publish, CancellationToken ct) =>
            DecideAsync(id, approve: true, reason: null, user, db, directory, publish, ct)).RequireAuthorization(Policies.ManagerOrAdmin);

        api.MapPost("/{id:guid}/reject", (Guid id, RejectRequest r, ClaimsPrincipal user, ExpensesContext db, IEmployeeDirectory directory, IPublishEndpoint publish, CancellationToken ct) =>
            DecideAsync(id, approve: false, r.Reason, user, db, directory, publish, ct)).RequireAuthorization(Policies.ManagerOrAdmin);

        // For Payroll: approved, not yet paid claims (approved before the end of that month), per employee.
        api.MapGet("/payroll", async (int year, int month, ExpensesContext db, CancellationToken ct) =>
        {
            var endOfMonth = new DateTime(year, month, 1, 0, 0, 0, DateTimeKind.Utc).AddMonths(1);
            var claims = await db.Claims.AsNoTracking()
                .Where(c => c.Status == ExpenseStatus.Approved && c.DecidedAtUtc < endOfMonth).ToListAsync(ct);
            return Results.Ok(claims.GroupBy(c => c.EmployeeId)
                .Select(g => new EmployeeReimbursement(g.Key, g.Sum(c => c.Amount), g.Select(c => c.Id).ToList())));
        }).RequireAuthorization(Policies.AdminOnly);
    }

    private static async Task<IResult> DecideAsync(Guid id, bool approve, string? reason, ClaimsPrincipal user, ExpensesContext db,
        IEmployeeDirectory directory, IPublishEndpoint publish, CancellationToken ct)
    {
        var claim = await db.Claims.FindAsync([id], ct);
        if (claim is null) return Results.NotFound();
        if (claim.Status != ExpenseStatus.Submitted) return Results.Conflict("This claim was already decided.");
        // The role (Manager) is not enough: it must be THIS employee's manager (or an admin), and never your own claim.
        if (!await directory.CanDecideForAsync(user, claim.EmployeeId, ct))
            return Results.Problem("You can only decide claims of your own team.", statusCode: 403);
        if (reason?.Length > 500) return Results.BadRequest("Reason: 500 characters max.");

        claim.Status = approve ? ExpenseStatus.Approved : ExpenseStatus.Rejected;
        claim.DecidedBy = user.Email();
        claim.DecidedAtUtc = DateTime.UtcNow;
        claim.RejectionReason = approve ? null : reason?.Trim();

        await publish.Publish(new ExpenseClaimDecidedIntegrationEvent(claim.Id, claim.EmployeeId, approve, claim.Amount, claim.Description,
            claim.RejectionReason), ct);
        await db.SaveChangesAsync(ct); // claim + outbox message together
        return Results.NoContent();
    }
}
