using System.Security.Claims;
using BuildingBlocks.Auth;
using BuildingBlocks.ReferenceData;
using BuildingBlocks.Messaging.Events;
using Development.Api.Data;
using Development.Api.Models;
using MassTransit;
using Microsoft.EntityFrameworkCore;

namespace Development.Api.Endpoints;

public record CreateCourseRequest(string Title, string Description, string Category, string Provider, decimal DurationHours, bool Mandatory, int? ValidityMonths);
public record AssignRequest(Guid EmployeeId, string EmployeeName, DateOnly? DueDate);
public record EnrollmentDto(Guid Id, Guid CourseId, string CourseTitle, string Category, bool Mandatory, Guid EmployeeId, string EmployeeName,
    string State, DateOnly? DueDate, DateTime AssignedAtUtc, DateTime? CompletedAtUtc, DateOnly? ExpiresOn);

public static class TrainingEndpoints
{
    public static void MapTrainingEndpoints(this IEndpointRouteBuilder app)
    {
        var api = app.MapGroup("/api/development");

        api.MapGet("/courses", async (DevelopmentContext db, CancellationToken ct) =>
            Results.Ok(await db.Courses.AsNoTracking().Where(c => c.IsActive).OrderByDescending(c => c.Mandatory).ThenBy(c => c.Title).ToListAsync(ct)));

        api.MapPost("/courses", async (CreateCourseRequest r, DevelopmentContext db, CancellationToken ct) =>
        {
            if (string.IsNullOrWhiteSpace(r.Title) || r.Title.Length > 200 || r.DurationHours is <= 0 or > 500 || r.ValidityMonths is < 1 or > 120)
                return Results.BadRequest("Title, a duration (hours) and a valid validity (1-120 months) are required.");
            if (!await db.IsActiveLookupAsync("CourseCategory", r.Category, ct)) return Results.BadRequest($"'{r.Category}' is not a course category.");
            var course = new Course
            {
                Id = Guid.NewGuid(), Title = r.Title.Trim(), Description = r.Description?.Trim() ?? "", Category = r.Category, Provider = r.Provider?.Trim() ?? "",
                DurationHours = r.DurationHours, Mandatory = r.Mandatory, ValidityMonths = r.ValidityMonths
            };
            db.Courses.Add(course);
            await db.SaveChangesAsync(ct);
            return Results.Created($"/api/development/courses/{course.Id}", course);
        }).RequireAuthorization(Policies.AdminOnly);

        api.MapPost("/courses/{id:guid}/archive", async (Guid id, DevelopmentContext db, CancellationToken ct) =>
            await db.Courses.Where(c => c.Id == id).ExecuteUpdateAsync(s => s.SetProperty(c => c.IsActive, false), ct) == 0 ? Results.NotFound() : Results.NoContent())
            .RequireAuthorization(Policies.AdminOnly);

        // I sign up myself.
        api.MapPost("/courses/{id:guid}/enroll", async (Guid id, ClaimsPrincipal user, DevelopmentContext db, CancellationToken ct) =>
        {
            if (user.EmployeeId() is not { } me) return Results.Problem("Only employees can enroll.", statusCode: 403);
            var result = await TrainingRules.AssignAsync(db, id, me, user.Email(), null, ct);
            if (result.Error is not null) return Results.Conflict(result.Error);
            await db.SaveChangesAsync(ct);
            return Results.Ok(result.Enrollment!.Id);
        });

        // A manager / HR assigns a course to someone (they get an email + a bell notification).
        api.MapPost("/courses/{id:guid}/assign", async (Guid id, AssignRequest r, DevelopmentContext db, IPublishEndpoint publish, CancellationToken ct) =>
        {
            var result = await TrainingRules.AssignAsync(db, id, r.EmployeeId, r.EmployeeName, r.DueDate, ct);
            if (result.Error is not null) return Results.Conflict(result.Error);
            var e = result.Enrollment!;
            await publish.Publish(new TrainingAssignedIntegrationEvent(e.Id, e.EmployeeId, e.Course!.Title, e.Course.Mandatory, e.DueDate), ct);
            await db.SaveChangesAsync(ct);
            return Results.Ok(e.Id);
        }).RequireAuthorization(Policies.ManagerOrAdmin);

        api.MapPost("/enrollments/{id:guid}/complete", async (Guid id, ClaimsPrincipal user, DevelopmentContext db, CancellationToken ct) =>
        {
            var e = await db.Enrollments.Include(x => x.Course).FirstOrDefaultAsync(x => x.Id == id, ct);
            if (e is null) return Results.NotFound();
            if (e.EmployeeId != user.EmployeeId() && !user.IsInRole(Roles.Admin)) return Results.Problem("Not your training.", statusCode: 403);
            if (e.Status == EnrollmentStatus.Completed) return Results.Conflict("Already completed.");

            e.Status = EnrollmentStatus.Completed;
            e.CompletedAtUtc = DateTime.UtcNow;
            e.ExpiresOn = e.Course!.ValidityMonths is { } months ? DateOnly.FromDateTime(DateTime.UtcNow).AddMonths(months) : null;
            await db.SaveChangesAsync(ct);
            return Results.NoContent();
        });

        api.MapGet("/training/mine", async (ClaimsPrincipal user, DevelopmentContext db, CancellationToken ct) =>
            user.EmployeeId() is { } me ? Results.Ok(await TrainingRules.ListAsync(db, db.Enrollments.Where(e => e.EmployeeId == me), ct)) : Results.Ok(Array.Empty<EnrollmentDto>()));

        // Compliance view for HR / managers: every enrollment of every employee.
        api.MapGet("/training/enrollments", async (DevelopmentContext db, CancellationToken ct) =>
            Results.Ok(await TrainingRules.ListAsync(db, db.Enrollments, ct))).RequireAuthorization(Policies.ManagerOrAdmin);
    }
}

public static class TrainingRules
{
    public record AssignResult(Enrollment? Enrollment, string? Error);

    // One OPEN enrollment per person per course. A completed one can be redone once its certificate has expired.
    public static async Task<AssignResult> AssignAsync(DevelopmentContext db, Guid courseId, Guid employeeId, string employeeName, DateOnly? dueDate, CancellationToken ct)
    {
        var course = await db.Courses.FirstOrDefaultAsync(c => c.Id == courseId && c.IsActive, ct);
        if (course is null) return new(null, "This course doesn't exist.");
        var today = DateOnly.FromDateTime(DateTime.UtcNow);
        var existing = await db.Enrollments.Where(e => e.EmployeeId == employeeId && e.CourseId == courseId).ToListAsync(ct);
        if (existing.Any(e => e.Status == EnrollmentStatus.Assigned)) return new(null, "Already assigned and not finished yet.");
        if (existing.Any(e => e.Status == EnrollmentStatus.Completed && (e.ExpiresOn is null || e.ExpiresOn >= today))) return new(null, "Already completed (certificate still valid).");

        var enrollment = new Enrollment
        {
            Id = Guid.NewGuid(), CourseId = courseId, Course = course, EmployeeId = employeeId, EmployeeName = employeeName.Trim(),
            Status = EnrollmentStatus.Assigned, DueDate = dueDate, AssignedAtUtc = DateTime.UtcNow
        };
        db.Enrollments.Add(enrollment); // the CALLER saves (so it can add the outbox message in the same transaction)
        return new(enrollment, null);
    }

    public static async Task<List<EnrollmentDto>> ListAsync(DevelopmentContext db, IQueryable<Enrollment> query, CancellationToken ct)
    {
        var today = DateOnly.FromDateTime(DateTime.UtcNow);
        var warningDays = (int)await db.NumberSettingAsync("ExpiryWarningDays", ct); // company setting
        var list = await query.AsNoTracking().Include(e => e.Course).OrderByDescending(e => e.AssignedAtUtc).ToListAsync(ct);
        return list.Select(e => new EnrollmentDto(e.Id, e.CourseId, e.Course!.Title, e.Course.Category, e.Course.Mandatory, e.EmployeeId, e.EmployeeName,
            State(e, today, warningDays), e.DueDate, e.AssignedAtUtc, e.CompletedAtUtc, e.ExpiresOn)).ToList();
    }

    // The state people care about (computed, never stored, so it can't get out of date).
    private static string State(Enrollment e, DateOnly today, int warningDays) => e.Status switch
    {
        EnrollmentStatus.Completed when e.ExpiresOn < today => "Expired",
        EnrollmentStatus.Completed when e.ExpiresOn < today.AddDays(warningDays) => "ExpiringSoon",
        EnrollmentStatus.Completed => "Completed",
        _ when e.DueDate < today => "Overdue",
        _ => "Assigned"
    };
}
