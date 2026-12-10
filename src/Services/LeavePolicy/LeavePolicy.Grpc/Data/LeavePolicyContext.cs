using LeavePolicy.Grpc.Models;
using Microsoft.EntityFrameworkCore;

namespace LeavePolicy.Grpc.Data;

public class LeavePolicyContext(DbContextOptions<LeavePolicyContext> options) : DbContext(options)
{
    public DbSet<Entitlement> Entitlements => Set<Entitlement>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<Entitlement>(e =>
        {
            e.Property(x => x.LeaveType).HasMaxLength(50).IsRequired();
            e.HasIndex(x => x.LeaveType).IsUnique();

            // Seed data: the default company policy (created by the migration).
            e.HasData(
                new Entitlement { Id = 1, LeaveType = "Annual", DaysPerYear = 21 },
                new Entitlement { Id = 2, LeaveType = "Sick", DaysPerYear = 14 },
                new Entitlement { Id = 3, LeaveType = "Unpaid", DaysPerYear = 30 });
        });
    }
}
