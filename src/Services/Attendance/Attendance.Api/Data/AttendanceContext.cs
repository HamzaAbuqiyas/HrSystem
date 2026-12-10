using Attendance.Api.Models;
using Microsoft.EntityFrameworkCore;

namespace Attendance.Api.Data;

public class AttendanceContext(DbContextOptions<AttendanceContext> options) : DbContext(options)
{
    public DbSet<AttendanceRecord> Records => Set<AttendanceRecord>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<AttendanceRecord>(e =>
        {
            e.ToTable("attendance_records");
            e.HasIndex(r => new { r.EmployeeId, r.Date }).IsUnique(); // one check-in per employee per day
            e.HasIndex(r => r.Date);
            e.Ignore(r => r.IsCheckedOut);
            e.Ignore(r => r.HoursWorked);
        });
    }
}
