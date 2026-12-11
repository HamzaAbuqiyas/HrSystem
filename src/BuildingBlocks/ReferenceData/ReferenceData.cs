using Microsoft.EntityFrameworkCore;

namespace BuildingBlocks.ReferenceData;

// REFERENCE DATA = the lists and numbers a business changes without a developer:
// expense categories, asset types, the maximum claim amount... They live in two tables in each service's database.
// (Workflow states like Submitted -> Approved stay enums in code: they are rules of the program, not data.)

// One row of an admin-managed list. "Kind" says which list: "ExpenseCategory", "AssetType"...
public class LookupItem
{
    public int Id { get; set; }
    public string Kind { get; set; } = string.Empty;
    public string Name { get; set; } = string.Empty;   // never renamed: old records store this name
    public bool IsActive { get; set; } = true;          // switched off = not offered for NEW records
    public int SortOrder { get; set; }
}

// One configurable number/text, e.g. "MaxClaimAmount" = "10000" (Min/Max protect against typos).
public class Setting
{
    public string Key { get; set; } = string.Empty;
    public string Value { get; set; } = string.Empty;
    public string Description { get; set; } = string.Empty;
    public decimal? Min { get; set; }
    public decimal? Max { get; set; }
}

public static class ReferenceDataModel
{
    // Call from OnModelCreating: adds the two tables to the service's database.
    public static ModelBuilder AddReferenceData(this ModelBuilder b)
    {
        b.Entity<LookupItem>(e =>
        {
            e.ToTable("Lookups");
            e.Property(x => x.Kind).HasMaxLength(50);
            e.Property(x => x.Name).HasMaxLength(50);
            e.HasIndex(x => new { x.Kind, x.Name }).IsUnique();
        });
        b.Entity<Setting>(e =>
        {
            e.ToTable("Settings");
            e.HasKey(x => x.Key);
            e.Property(x => x.Key).HasMaxLength(100);
            e.Property(x => x.Value).HasMaxLength(500);
            e.Property(x => x.Description).HasMaxLength(300);
            e.Property(x => x.Min).HasPrecision(18, 4);
            e.Property(x => x.Max).HasPrecision(18, 4);
        });
        return b;
    }

    // Business code asks the database, e.g. "is 'Travel' an active expense category?"
    public static Task<bool> IsActiveLookupAsync(this DbContext db, string kind, string? name, CancellationToken ct = default) =>
        db.Set<LookupItem>().AnyAsync(l => l.Kind == kind && l.Name == name && l.IsActive, ct);

    public static async Task<decimal> NumberSettingAsync(this DbContext db, string key, CancellationToken ct = default)
    {
        var setting = await db.Set<Setting>().AsNoTracking().FirstOrDefaultAsync(s => s.Key == key, ct)
            ?? throw new InvalidOperationException($"Setting '{key}' is missing: check seed/reference.");
        return decimal.Parse(setting.Value, System.Globalization.CultureInfo.InvariantCulture);
    }
}
