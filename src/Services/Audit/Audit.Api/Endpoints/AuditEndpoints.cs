using System.Security.Claims;
using Audit.Api.Data;
using BuildingBlocks.Auth;
using Microsoft.EntityFrameworkCore;

namespace Audit.Api.Endpoints;

public static class AuditEndpoints
{
    public static void MapAuditEndpoints(this IEndpointRouteBuilder app)
    {
        var api = app.MapGroup("/api/audit");

        // HR: the full trail, newest first, with filters and paging.
        api.MapGet("/", async (string? type, string? source, Guid? employeeId, int? page, AuditContext db, CancellationToken ct) =>
        {
            const int pageSize = 50;
            var query = db.Entries.AsNoTracking();
            if (!string.IsNullOrEmpty(type)) query = query.Where(a => a.EventType == type);
            if (!string.IsNullOrEmpty(source)) query = query.Where(a => a.Source == source);
            if (employeeId is not null) query = query.Where(a => a.EmployeeId == employeeId);

            var total = await query.CountAsync(ct);
            var items = await query.OrderByDescending(a => a.OccurredOnUtc).Skip(((page ?? 1) - 1) * pageSize).Take(pageSize)
                .Select(a => new { a.Id, a.EventType, a.Source, a.OccurredOnUtc, a.EmployeeId, a.Summary, a.PayloadJson })
                .ToListAsync(ct);
            return Results.Ok(new { total, page = page ?? 1, pageSize, items });
        }).RequireAuthorization(Policies.AdminOnly);

        api.MapGet("/types", async (AuditContext db, CancellationToken ct) =>
            Results.Ok(await db.Entries.Select(a => a.EventType).Distinct().OrderBy(t => t).ToListAsync(ct)))
            .RequireAuthorization(Policies.AdminOnly);

        // Everybody: MY notifications (the bell). Only events about me that have an employee message.
        api.MapGet("/notifications", async (ClaimsPrincipal user, AuditContext db, CancellationToken ct) =>
        {
            if (user.EmployeeId() is not { } me) return Results.Ok(Array.Empty<object>());
            return Results.Ok(await db.Entries.AsNoTracking()
                .Where(a => a.EmployeeId == me && a.EmployeeMessage != null)
                .OrderByDescending(a => a.OccurredOnUtc).Take(30)
                .Select(a => new { a.Id, a.Source, a.OccurredOnUtc, Message = a.EmployeeMessage })
                .ToListAsync(ct));
        });
    }
}
