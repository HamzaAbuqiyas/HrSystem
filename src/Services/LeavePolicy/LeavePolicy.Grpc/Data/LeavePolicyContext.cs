using LeavePolicy.Grpc.Models;
using Microsoft.EntityFrameworkCore;

namespace LeavePolicy.Grpc.Data;

public class LeavePolicyContext(DbContextOptions<LeavePolicyContext> options) : DbContext(options)
{
    public DbSet<Entitlement> Entitlements => Set<Entitlement>();
    public DbSet<PublicHoliday> PublicHolidays => Set<PublicHoliday>();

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

        modelBuilder.Entity<PublicHoliday>(e =>
        {
            e.Property(x => x.Name).HasMaxLength(100).IsRequired();
            e.HasIndex(x => x.Date).IsUnique(); // one holiday per date

            // A few fixed-date holidays. Admins add the others (religious holidays move every year).
            e.HasData(
                new PublicHoliday { Id = 1, Date = new DateOnly(2026, 12, 25), Name = "Christmas Day" },
                new PublicHoliday { Id = 2, Date = new DateOnly(2027, 1, 1), Name = "New Year's Day" },
                new PublicHoliday { Id = 3, Date = new DateOnly(2027, 5, 1), Name = "Labour Day" },
                new PublicHoliday { Id = 4, Date = new DateOnly(2027, 5, 25), Name = "Independence Day" },
                new PublicHoliday { Id = 5, Date = new DateOnly(2027, 12, 25), Name = "Christmas Day" });
        });
    }
}
