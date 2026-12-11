using System.Security.Claims;
using BuildingBlocks.Auth;
using BuildingBlocks.Messaging.Events;
using MassTransit;
using Microsoft.EntityFrameworkCore;
using Onboarding.Api.Data;
using Onboarding.Api.Models;

namespace Onboarding.Api.Endpoints;

public record TaskDto(Guid Id, string Title, TaskOwner Owner, DateOnly DueDate, DateTime? DoneAtUtc, string? DoneBy);
public record ChecklistDto(Guid Id, Guid EmployeeId, string EmployeeName, ChecklistKind Kind, DateOnly StartDate, DateTime? CompletedAtUtc,
    int Progress, int Overdue, List<TaskDto> Tasks);
public record TemplateRequest(ChecklistKind Kind, string Title, TaskOwner Owner, int DueOffsetDays);

public static class OnboardingEndpoints
{
    public static void MapOnboardingEndpoints(this IEndpointRouteBuilder app)
    {
        var api = app.MapGroup("/api/onboarding");

        // HR + managers: every checklist (open ones first).
        api.MapGet("/checklists", async (bool? includeCompleted, OnboardingContext db, CancellationToken ct) =>
        {
            var query = db.Checklists.AsNoTracking().Include(c => c.Tasks).AsQueryable();
            if (includeCompleted != true) query = query.Where(c => c.CompletedAtUtc == null);
            var list = await query.OrderByDescending(c => c.CreatedAtUtc).Take(100).ToListAsync(ct);
            return Results.Ok(list.Select(ToDto));
        }).RequireAuthorization(Policies.ManagerOrAdmin);

        // An employee: my own checklists.
        api.MapGet("/mine", async (ClaimsPrincipal user, OnboardingContext db, CancellationToken ct) =>
        {
            if (user.EmployeeId() is not { } me) return Results.Ok(Array.Empty<ChecklistDto>());
            var list = await db.Checklists.AsNoTracking().Include(c => c.Tasks).Where(c => c.EmployeeId == me)
                .OrderByDescending(c => c.CreatedAtUtc).ToListAsync(ct);
            return Results.Ok(list.Select(ToDto));
        });

        // Tick / untick a task. Managers + HR: any task. An employee: only THEIR OWN "Employee" tasks.
        api.MapPost("/tasks/{id:guid}/toggle", async (Guid id, ClaimsPrincipal user, OnboardingContext db, IPublishEndpoint publish, CancellationToken ct) =>
        {
            var task = await db.Tasks.FindAsync([id], ct);
            if (task is null) return Results.NotFound();
            var checklist = await db.Checklists.Include(c => c.Tasks).FirstAsync(c => c.Id == task.ChecklistId, ct);

            var isOwnEmployeeTask = task.Owner == TaskOwner.Employee && checklist.EmployeeId == user.EmployeeId();
            if (!user.IsManagerOrAdmin() && !isOwnEmployeeTask) return Results.Problem("You can't change this task.", statusCode: 403);

            var done = task.DoneAtUtc is null;
            task.DoneAtUtc = done ? DateTime.UtcNow : null;
            task.DoneBy = done ? user.Email() : null;

            var wasComplete = checklist.CompletedAtUtc is not null;
            var isComplete = checklist.Tasks.All(t => t.DoneAtUtc is not null);
            checklist.CompletedAtUtc = isComplete ? (checklist.CompletedAtUtc ?? DateTime.UtcNow) : null;
            if (isComplete && !wasComplete)
                await publish.Publish(new ChecklistCompletedIntegrationEvent(checklist.Id, checklist.EmployeeId, checklist.EmployeeName, checklist.Kind.ToString()), ct);

            await db.SaveChangesAsync(ct); // task + checklist + outbox message, one transaction
            return Results.Ok(ToDto(checklist));
        });

        // ---- Templates (HR) ----
        var admin = api.MapGroup("/templates").RequireAuthorization(Policies.AdminOnly);
        admin.MapGet("/", async (OnboardingContext db, CancellationToken ct) =>
            Results.Ok(await db.Templates.AsNoTracking().OrderBy(t => t.Kind).ThenBy(t => t.DueOffsetDays).ThenBy(t => t.SortOrder).ToListAsync(ct)));

        admin.MapPost("/", async (TemplateRequest r, OnboardingContext db, CancellationToken ct) =>
        {
            if (string.IsNullOrWhiteSpace(r.Title) || r.Title.Length > 200 || r.DueOffsetDays is < -60 or > 180)
                return Results.BadRequest("A title (200 characters max) and a due offset between -60 and 180 days are required.");
            var order = (await db.Templates.MaxAsync(t => (int?)t.SortOrder, ct) ?? 0) + 1;
            var template = new TemplateTask { Id = Guid.NewGuid(), Kind = r.Kind, Title = r.Title.Trim(), Owner = r.Owner, DueOffsetDays = r.DueOffsetDays, SortOrder = order };
            db.Templates.Add(template);
            await db.SaveChangesAsync(ct);
            return Results.Created($"/api/onboarding/templates/{template.Id}", template);
        });

        admin.MapDelete("/{id:guid}", async (Guid id, OnboardingContext db, CancellationToken ct) =>
            await db.Templates.Where(t => t.Id == id).ExecuteDeleteAsync(ct) == 0 ? Results.NotFound() : Results.NoContent());
    }

    private static ChecklistDto ToDto(Checklist c)
    {
        var today = DateOnly.FromDateTime(DateTime.UtcNow);
        return new ChecklistDto(c.Id, c.EmployeeId, c.EmployeeName, c.Kind, c.StartDate, c.CompletedAtUtc, c.Progress,
            c.Tasks.Count(t => t.DoneAtUtc is null && t.DueDate < today),
            c.Tasks.OrderBy(t => t.DueDate).ThenBy(t => t.SortOrder).Select(t => new TaskDto(t.Id, t.Title, t.Owner, t.DueDate, t.DoneAtUtc, t.DoneBy)).ToList());
    }
}
