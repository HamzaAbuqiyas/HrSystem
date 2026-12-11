using BuildingBlocks.Auth;
using BuildingBlocks.ReferenceData;
using System.Security.Claims;
using Assets.Api.Data;
using Assets.Api.Models;
using Microsoft.EntityFrameworkCore;

namespace Assets.Api.Endpoints;

public record CreateAssetRequest(string Type, string Model, string SerialNumber, DateOnly? PurchaseDate, decimal? PurchaseCost);
public record AssignRequest(Guid EmployeeId, string EmployeeName);
public record ReturnRequest(string? Note);
public record StatusRequest(AssetStatus Status);

public static class AssetEndpoints
{
    public static void MapAssetEndpoints(this IEndpointRouteBuilder app)
    {
        var api = app.MapGroup("/api/assets");
        var admin = api.MapGroup("").RequireAuthorization(Policies.AdminOnly);

        // Any employee: "what equipment do I have?"
        api.MapGet("/mine", async (ClaimsPrincipal user, AssetsContext db, CancellationToken ct) =>
            user.EmployeeId() is { } me
                ? Results.Ok(await db.Assets.AsNoTracking().Where(a => a.AssignedToEmployeeId == me).OrderBy(a => a.Tag).ToListAsync(ct))
                : Results.Ok(Array.Empty<Asset>()));

        admin.MapGet("/", async (AssetStatus? status, AssetsContext db, CancellationToken ct) =>
        {
            var query = db.Assets.AsNoTracking();
            if (status is not null) query = query.Where(a => a.Status == status);
            return Results.Ok(await query.OrderBy(a => a.Tag).ToListAsync(ct));
        });

        admin.MapPost("/", async (CreateAssetRequest r, AssetsContext db, CancellationToken ct) =>
        {
            if (string.IsNullOrWhiteSpace(r.Model) || string.IsNullOrWhiteSpace(r.SerialNumber) || r.Model.Length > 100 || r.SerialNumber.Length > 100 || r.PurchaseCost < 0)
                return Results.BadRequest("Model and serial number are required (100 characters max).");
            if (!await db.IsActiveLookupAsync("AssetType", r.Type, ct)) return Results.BadRequest($"'{r.Type}' is not an asset type.");
            var serial = r.SerialNumber.Trim().ToUpperInvariant();
            if (await db.Assets.AnyAsync(a => a.SerialNumber == serial, ct))
                return Results.Conflict("An asset with this serial number already exists.");

            // Tag = type prefix + next number: LAP-0001, MON-0002...
            // Types are admin data: "TV" or "3D Printer" must work too (a test caught [..3] crashing on short names).
            var letters = new string(r.Type.Where(char.IsLetterOrDigit).Take(3).ToArray()).ToUpperInvariant();
            var prefix = letters.Length > 0 ? letters : "AST";
            var count = await db.Assets.CountAsync(a => a.Type == r.Type, ct);
            var asset = new Asset
            {
                Id = Guid.NewGuid(), Tag = $"{prefix}-{count + 1:0000}", Type = r.Type, Model = r.Model.Trim(), SerialNumber = serial,
                PurchaseDate = r.PurchaseDate, PurchaseCost = r.PurchaseCost
            };
            db.Assets.Add(asset);
            await db.SaveChangesAsync(ct);
            return Results.Created($"/api/assets/{asset.Id}", asset);
        });

        admin.MapPost("/{id:guid}/assign", async (Guid id, AssignRequest r, AssetsContext db, CancellationToken ct) =>
        {
            var asset = await db.Assets.FindAsync([id], ct);
            if (asset is null) return Results.NotFound();
            if (asset.Status != AssetStatus.Available) return Results.Conflict($"{asset.Tag} is not available ({asset.Status}).");
            if (r.EmployeeId == Guid.Empty || string.IsNullOrWhiteSpace(r.EmployeeName)) return Results.BadRequest("Choose an employee.");

            var now = DateTime.UtcNow;
            asset.Status = AssetStatus.Assigned;
            asset.AssignedToEmployeeId = r.EmployeeId;
            asset.AssignedToName = r.EmployeeName.Trim();
            asset.AssignedAtUtc = now;
            db.Assignments.Add(new AssetAssignment { Id = Guid.NewGuid(), AssetId = id, EmployeeId = r.EmployeeId, EmployeeName = asset.AssignedToName, AssignedAtUtc = now });
            await db.SaveChangesAsync(ct);
            return Results.NoContent();
        });

        admin.MapPost("/{id:guid}/return", async (Guid id, ReturnRequest r, AssetsContext db, CancellationToken ct) =>
        {
            var asset = await db.Assets.FindAsync([id], ct);
            if (asset is null) return Results.NotFound();
            if (asset.Status != AssetStatus.Assigned) return Results.Conflict($"{asset.Tag} is not assigned.");
            await ReturnAsync(db, asset, r.Note, ct);
            await db.SaveChangesAsync(ct);
            return Results.NoContent();
        });

        admin.MapPost("/{id:guid}/status", async (Guid id, StatusRequest r, AssetsContext db, CancellationToken ct) =>
        {
            var asset = await db.Assets.FindAsync([id], ct);
            if (asset is null) return Results.NotFound();
            if (r.Status == AssetStatus.Assigned || asset.Status == AssetStatus.Assigned)
                return Results.Conflict("Use assign / return for assigned assets.");
            asset.Status = r.Status;
            await db.SaveChangesAsync(ct);
            return Results.NoContent();
        });

        admin.MapGet("/{id:guid}/history", async (Guid id, AssetsContext db, CancellationToken ct) =>
            Results.Ok(await db.Assignments.AsNoTracking().Where(h => h.AssetId == id).OrderByDescending(h => h.AssignedAtUtc).ToListAsync(ct)));
    }

    // Used by the endpoint AND by the consumer (employee left): close the open history row, free the asset.
    public static async Task ReturnAsync(AssetsContext db, Asset asset, string? note, CancellationToken ct)
    {
        var open = await db.Assignments.FirstOrDefaultAsync(h => h.AssetId == asset.Id && h.ReturnedAtUtc == null, ct);
        if (open is not null)
        {
            open.ReturnedAtUtc = DateTime.UtcNow;
            open.ReturnNote = note?.Trim();
        }
        asset.Status = AssetStatus.Available;
        asset.AssignedToEmployeeId = null;
        asset.AssignedToName = null;
        asset.AssignedAtUtc = null;
    }
}
