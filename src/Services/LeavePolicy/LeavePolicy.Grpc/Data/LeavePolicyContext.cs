using LeavePolicy.Grpc.Models;
using Microsoft.EntityFrameworkCore;

namespace LeavePolicy.Grpc.Data;

// No data in here: the starting rows come from seed/reference/*.json (see LeavePolicySeeder).
public class LeavePolicyContext(DbContextOptions<LeavePolicyContext> options) : DbContext(options)
{
    public DbSet<Entitlement> Entitlements => Set<Entitlement>();
    public DbSet<PublicHoliday> PublicHolidays => Set<PublicHoliday>();
    public DbSet<WeekendDay> WeekendDays => Set<WeekendDay>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<Entitlement>(e =>
        {
            e.Property(x => x.LeaveType).HasMaxLength(50).IsRequired();
            e.HasIndex(x => x.LeaveType).IsUnique();
        });

        modelBuilder.Entity<PublicHoliday>(e =>
        {
            e.Property(x => x.Name).HasMaxLength(100).IsRequired();
            e.HasIndex(x => x.Date).IsUnique(); // one holiday per date
        });

        modelBuilder.Entity<WeekendDay>().HasIndex(x => x.Day).IsUnique();
    }
}
