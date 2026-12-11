using System.Globalization;
using BuildingBlocks.Auth;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;
using Microsoft.EntityFrameworkCore;

namespace BuildingBlocks.ReferenceData;

public record NewLookupRequest(string Name);
public record UpdateLookupRequest(bool IsActive, int SortOrder);
public record UpdateSettingRequest(string Value);

// The same admin endpoints in every service (written once, here):
//   GET  {base}/lookups/{kind}[?all=true]   PUT {base}/lookups/{kind}/{id}   POST {base}/lookups/{kind}
//   GET  {base}/settings                    PUT {base}/settings/{key}
public static class ReferenceDataEndpoints
{
    public static void MapReferenceData<TContext>(this IEndpointRouteBuilder app, string basePath, params string[] kinds)
        where TContext : DbContext
    {
        var known = kinds.ToHashSet(StringComparer.Ordinal);

        app.MapGet($"{basePath}/lookups/{{kind}}", async (string kind, bool? all, TContext db, CancellationToken ct) =>
        {
            if (!known.Contains(kind)) return Results.NotFound();
            var query = db.Set<LookupItem>().AsNoTracking().Where(l => l.Kind == kind);
            if (all != true) query = query.Where(l => l.IsActive);
            return Results.Ok(await query.OrderBy(l => l.SortOrder).ThenBy(l => l.Name).ToListAsync(ct));
        }).RequireAuthorization();

        app.MapPost($"{basePath}/lookups/{{kind}}", async (string kind, NewLookupRequest r, TContext db, CancellationToken ct) =>
        {
            if (!known.Contains(kind)) return Results.NotFound();
            var name = r.Name?.Trim() ?? "";
            if (name.Length is 0 or > 50) return Results.BadRequest("A name is required (50 characters max).");

            var items = db.Set<LookupItem>();
            if (await items.AnyAsync(l => l.Kind == kind && l.Name.ToLower() == name.ToLower(), ct))
                return Results.Conflict($"'{name}' already exists.");

            var order = (await items.Where(l => l.Kind == kind).MaxAsync(l => (int?)l.SortOrder, ct) ?? 0) + 1;
            var item = new LookupItem { Kind = kind, Name = name, SortOrder = order };
            items.Add(item);
            await db.SaveChangesAsync(ct);
            return Results.Created($"{basePath}/lookups/{kind}", item);
        }).RequireAuthorization(Policies.AdminOnly);

        // Only "active" and "order" change: the name is what old records point to, so it never changes.
        app.MapPut($"{basePath}/lookups/{{kind}}/{{id:int}}", async (string kind, int id, UpdateLookupRequest r, TContext db, CancellationToken ct) =>
        {
            var item = await db.Set<LookupItem>().FirstOrDefaultAsync(l => l.Kind == kind && l.Id == id, ct);
            if (item is null) return Results.NotFound();
            item.IsActive = r.IsActive;
            item.SortOrder = r.SortOrder;
            await db.SaveChangesAsync(ct);
            return Results.Ok(item);
        }).RequireAuthorization(Policies.AdminOnly);

        app.MapGet($"{basePath}/settings", async (TContext db, CancellationToken ct) =>
            Results.Ok(await db.Set<Setting>().AsNoTracking().OrderBy(s => s.Key).ToListAsync(ct)))
            .RequireAuthorization();

        app.MapPut($"{basePath}/settings/{{key}}", async (string key, UpdateSettingRequest r, TContext db, CancellationToken ct) =>
        {
            var setting = await db.Set<Setting>().FirstOrDefaultAsync(s => s.Key == key, ct);
            if (setting is null) return Results.NotFound();

            var value = r.Value?.Trim() ?? "";
            if (setting.Min is not null || setting.Max is not null) // a number setting: check it
            {
                if (!decimal.TryParse(value, NumberStyles.Number, CultureInfo.InvariantCulture, out var number))
                    return Results.BadRequest($"{key} must be a number.");
                if (number < setting.Min || number > setting.Max)
                    return Results.BadRequest($"{key} must be between {setting.Min:0.####} and {setting.Max:0.####}.");
                value = number.ToString(CultureInfo.InvariantCulture);
            }
            else if (value.Length is 0 or > 500) return Results.BadRequest($"{key} is required (500 characters max).");

            setting.Value = value;
            await db.SaveChangesAsync(ct);
            return Results.Ok(setting);
        }).RequireAuthorization(Policies.AdminOnly);
    }
}
