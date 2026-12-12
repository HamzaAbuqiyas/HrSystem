using Attendance.Api.Models;
using Attendance.Api.Repositories;

namespace Attendance.Api.Endpoints;

public record CheckRequest(Guid EmployeeId);

// A small service: plain Minimal APIs, no extra layers.
public static class AttendanceEndpoints
{
    public static void MapAttendanceEndpoints(this IEndpointRouteBuilder app)
    {
        var group = app.MapGroup("/api/attendance");

        // POST /api/attendance/check-in
        group.MapPost("/check-in", async (CheckRequest request, IAttendanceRepository repository, TimeProvider clock, CancellationToken ct) =>
        {
            var now = clock.GetUtcNow().UtcDateTime;
            var today = DateOnly.FromDateTime(now);

            if (await repository.GetForDayAsync(request.EmployeeId, today, ct) is not null)
                return Results.Conflict("Already checked in today.");

            var record = new AttendanceRecord { Id = Guid.NewGuid(), EmployeeId = request.EmployeeId, Date = today, CheckInUtc = now };
            await repository.AddAsync(record, ct);

            return Results.Created($"/api/attendance/employees/{record.EmployeeId}/today", record);
        });

        // POST /api/attendance/check-out
        group.MapPost("/check-out", async (CheckRequest request, IAttendanceRepository repository, TimeProvider clock, CancellationToken ct) =>
        {
            var now = clock.GetUtcNow().UtcDateTime;
            var record = await repository.GetForDayAsync(request.EmployeeId, DateOnly.FromDateTime(now), ct);

            if (record is null)
                return Results.NotFound("No check-in today.");

            if (record.IsCheckedOut)
                return Results.Conflict("Already checked out today.");

            record.CheckOutUtc = now;
            await repository.UpdateAsync(record, ct);

            return Results.Ok(record);
        });

        // GET /api/attendance/today   -> everyone who checked in today
        group.MapGet("/today", async (IAttendanceRepository repository, TimeProvider clock, CancellationToken ct) =>
            Results.Ok(await repository.GetDayAsync(DateOnly.FromDateTime(clock.GetUtcNow().UtcDateTime), ct)));

        // GET /api/attendance/today/count   -> { "count": 4210 }  (the dashboard only shows the number)
        group.MapGet("/today/count", async (IAttendanceRepository repository, TimeProvider clock, CancellationToken ct) =>
            Results.Ok(new { count = await repository.CountDayAsync(DateOnly.FromDateTime(clock.GetUtcNow().UtcDateTime), ct) }));

        // GET /api/attendance/employees/{employeeId}/today
        group.MapGet("/employees/{employeeId:guid}/today", async (Guid employeeId, IAttendanceRepository repository, TimeProvider clock, CancellationToken ct) =>
        {
            var record = await repository.GetForDayAsync(employeeId, DateOnly.FromDateTime(clock.GetUtcNow().UtcDateTime), ct);
            return record is null ? Results.NotFound() : Results.Ok(record);
        });

        // GET /api/attendance/employees/{employeeId}?from=2027-01-01&to=2027-01-31
        group.MapGet("/employees/{employeeId:guid}", async (Guid employeeId, DateOnly from, DateOnly to, IAttendanceRepository repository, CancellationToken ct) =>
            to < from
                ? Results.BadRequest("'to' can't be before 'from'.")
                : Results.Ok(await repository.GetHistoryAsync(employeeId, from, to, ct)));
    }
}
