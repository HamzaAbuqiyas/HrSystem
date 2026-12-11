using BuildingBlocks.Seeding;
using Microsoft.EntityFrameworkCore;

namespace BuildingBlocks.ReferenceData;

// Reads seed/reference/{service}.json:
//   { "lookups": { "ExpenseCategory": ["Travel", "Meals"] },
//     "settings": [ { "key": "MaxClaimAmount", "value": "10000", "description": "...", "min": 1, "max": 1000000 } ] }
// A list is filled only when it has NO rows; a setting is added only when its key is MISSING.
// So an admin's changes are never overwritten, and a setting added in a new version still appears.
public static class ReferenceDataSeeder
{
    private record SettingRow(string Key, string Value, string Description, decimal? Min, decimal? Max);
    private record ReferenceFile(Dictionary<string, List<string>>? Lookups, List<SettingRow>? Settings);

    public static async Task SeedReferenceDataAsync(this DbContext db, SeedFiles seed, string file, CancellationToken ct = default)
    {
        var data = await seed.ReferenceObjectAsync<ReferenceFile>(file, ct);
        if (data is null) return;

        var lookups = db.Set<LookupItem>();
        foreach (var (kind, names) in data.Lookups ?? [])
        {
            if (await lookups.AnyAsync(l => l.Kind == kind, ct)) continue;
            lookups.AddRange(names.Select((name, i) => new LookupItem { Kind = kind, Name = name, SortOrder = i + 1 }));
        }

        var settings = db.Set<Setting>();
        var existing = await settings.Select(s => s.Key).ToListAsync(ct);
        settings.AddRange((data.Settings ?? []).Where(s => !existing.Contains(s.Key))
            .Select(s => new Setting { Key = s.Key, Value = s.Value, Description = s.Description, Min = s.Min, Max = s.Max }));

        await db.SaveChangesAsync(ct);
    }
}
