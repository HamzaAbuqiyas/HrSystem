using Assets.Api.Models;
using BuildingBlocks.ReferenceData;
using Microsoft.EntityFrameworkCore;

namespace Assets.Api.Data;

public class AssetsContext(DbContextOptions<AssetsContext> options) : DbContext(options)
{
    public DbSet<Asset> Assets => Set<Asset>();
    public DbSet<AssetAssignment> Assignments => Set<AssetAssignment>();

    protected override void OnModelCreating(ModelBuilder b)
    {
        b.Entity<Asset>(e =>
        {
            e.HasIndex(a => a.Tag).IsUnique();
            e.HasIndex(a => a.SerialNumber).IsUnique();
            e.HasIndex(a => a.AssignedToEmployeeId);
            e.Property(a => a.Tag).HasMaxLength(20);
            e.Property(a => a.Model).HasMaxLength(100);
            e.Property(a => a.SerialNumber).HasMaxLength(100);
            e.Property(a => a.AssignedToName).HasMaxLength(201);
            e.Property(a => a.PurchaseCost).HasPrecision(18, 2);
            e.Property(a => a.Type).HasMaxLength(50);
            e.Property(a => a.Status).HasConversion<string>().HasMaxLength(20);
            e.HasMany(a => a.History).WithOne().HasForeignKey(h => h.AssetId);
        });
        b.AddReferenceData(); // Lookups + Settings tables (admin-managed reference data)
        b.Entity<AssetAssignment>(e =>
        {
            e.Property(h => h.EmployeeName).HasMaxLength(201);
            e.Property(h => h.ReturnNote).HasMaxLength(500);
        });
    }
}
