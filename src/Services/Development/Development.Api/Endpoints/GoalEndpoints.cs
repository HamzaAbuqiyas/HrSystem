using System.Security.Claims;
using BuildingBlocks.Auth;
using Development.Api.Data;
using Development.Api.Models;
using Microsoft.EntityFrameworkCore;

namespace Development.Api.Endpoints;

public record NewKeyResult(string Title, decimal Start, decimal Target, string? Unit);
public record CreateGoalRequest(Guid? EmployeeId, string Title, string? Description, int Year, int Quarter, List<NewKeyResult> KeyResults);
public record UpdateProgressRequest(decimal Current);
public record KeyResultDto(Guid Id, string Title, decimal Start, decimal Target, decimal Current, string? Unit, int Progress);
public record GoalDto(Guid Id, Guid EmployeeId, string Title, string? Description, int Year, int Quarter, int Progress, string CreatedBy, List<KeyResultDto> KeyResults);

public static class GoalEndpoints
{
    public static void MapGoalEndpoints(this IEndpointRouteBuilder app)
    {
        var api = app.MapGroup("/api/development/goals");

        // My goals, or (manager / HR) someone else's.
        api.MapGet("/", async (Guid? employeeId, int? year, int? quarter, ClaimsPrincipal user, DevelopmentContext db, CancellationToken ct) =>
        {
            var target = employeeId ?? user.EmployeeId();
            if (target is null) return Results.Ok(Array.Empty<GoalDto>());
            if (target != user.EmployeeId() && !user.IsManagerOrAdmin()) return Results.Problem("You can only see your own goals.", statusCode: 403);

            var query = db.Goals.AsNoTracking().Include(g => g.KeyResults).Where(g => g.EmployeeId == target);
            if (year is not null) query = query.Where(g => g.Year == year);
            if (quarter is not null) query = query.Where(g => g.Quarter == quarter);
            var goals = await query.OrderByDescending(g => g.Year).ThenByDescending(g => g.Quarter).ThenBy(g => g.CreatedAtUtc).ToListAsync(ct);
            return Results.Ok(goals.Select(ToDto));
        });

        // Team view: average progress per employee for one quarter.
        api.MapGet("/summary", async (int year, int quarter, DevelopmentContext db, CancellationToken ct) =>
        {
            var goals = await db.Goals.AsNoTracking().Include(g => g.KeyResults).Where(g => g.Year == year && g.Quarter == quarter).ToListAsync(ct);
            return Results.Ok(goals.GroupBy(g => g.EmployeeId).Select(g => new { EmployeeId = g.Key, Goals = g.Count(), Progress = (int)Math.Round(g.Average(x => x.Progress)) }));
        }).RequireAuthorization(Policies.ManagerOrAdmin);

        api.MapPost("/", async (CreateGoalRequest r, ClaimsPrincipal user, DevelopmentContext db, CancellationToken ct) =>
        {
            var target = r.EmployeeId ?? user.EmployeeId();
            if (target is null) return Results.BadRequest("Choose an employee.");
            if (target != user.EmployeeId() && !user.IsManagerOrAdmin()) return Results.Problem("You can only set your own goals.", statusCode: 403);
            if (string.IsNullOrWhiteSpace(r.Title) || r.Title.Length > 200 || r.Description?.Length > 2000) return Results.BadRequest("A title is required (200 characters max).");
            if (r.Quarter is < 1 or > 4 || r.Year is < 2020 or > 2100) return Results.BadRequest("Invalid quarter.");
            if (r.KeyResults is not { Count: >= 1 and <= 5 }) return Results.BadRequest("A goal needs 1 to 5 key results.");
            if (r.KeyResults.Any(k => string.IsNullOrWhiteSpace(k.Title) || k.Title.Length > 200 || k.Start == k.Target || k.Unit?.Length > 20))
                return Results.BadRequest("Each key result needs a title and a target different from its start.");

            var goal = new Goal
            {
                Id = Guid.NewGuid(), EmployeeId = target.Value, Title = r.Title.Trim(), Description = r.Description?.Trim(), Year = r.Year, Quarter = r.Quarter,
                CreatedAtUtc = DateTime.UtcNow, CreatedBy = user.Email(),
                KeyResults = r.KeyResults.Select(k => new KeyResult { Id = Guid.NewGuid(), Title = k.Title.Trim(), Start = k.Start, Target = k.Target, Current = k.Start, Unit = k.Unit?.Trim() }).ToList()
            };
            db.Goals.Add(goal);
            await db.SaveChangesAsync(ct);
            return Results.Created($"/api/development/goals/{goal.Id}", ToDto(goal));
        });

        api.MapPut("/key-results/{id:guid}", async (Guid id, UpdateProgressRequest r, ClaimsPrincipal user, DevelopmentContext db, CancellationToken ct) =>
        {
            var kr = await db.KeyResults.FindAsync([id], ct);
            if (kr is null) return Results.NotFound();
            var goal = await db.Goals.Include(g => g.KeyResults).FirstAsync(g => g.Id == kr.GoalId, ct);
            if (goal.EmployeeId != user.EmployeeId() && !user.IsManagerOrAdmin()) return Results.Problem("Not your goal.", statusCode: 403);
            kr.Current = r.Current;
            await db.SaveChangesAsync(ct);
            return Results.Ok(ToDto(goal));
        });

        api.MapDelete("/{id:guid}", async (Guid id, ClaimsPrincipal user, DevelopmentContext db, CancellationToken ct) =>
        {
            var goal = await db.Goals.FindAsync([id], ct);
            if (goal is null) return Results.NotFound();
            if (goal.EmployeeId != user.EmployeeId() && !user.IsManagerOrAdmin()) return Results.Problem("Not your goal.", statusCode: 403);
            db.Goals.Remove(goal);
            await db.SaveChangesAsync(ct);
            return Results.NoContent();
        });
    }

    private static GoalDto ToDto(Goal g) => new(g.Id, g.EmployeeId, g.Title, g.Description, g.Year, g.Quarter, g.Progress, g.CreatedBy,
        g.KeyResults.Select(k => new KeyResultDto(k.Id, k.Title, k.Start, k.Target, k.Current, k.Unit, (int)Math.Round(k.Progress))).ToList());
}
