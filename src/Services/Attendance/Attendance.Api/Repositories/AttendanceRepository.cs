using Attendance.Api.Data;
using Attendance.Api.Models;
using Microsoft.EntityFrameworkCore;

namespace Attendance.Api.Repositories;

// The REAL repository: always talks to PostgreSQL.
public class AttendanceRepository(AttendanceContext db) : IAttendanceRepository
{
    public Task<AttendanceRecord?> GetForDayAsync(Guid employeeId, DateOnly date, CancellationToken cancellationToken = default) =>
        db.Records.AsNoTracking().FirstOrDefaultAsync(r => r.EmployeeId == employeeId && r.Date == date, cancellationToken);

    public async Task<IReadOnlyList<AttendanceRecord>> GetDayAsync(DateOnly date, CancellationToken cancellationToken = default) =>
        await db.Records.AsNoTracking().Where(r => r.Date == date).OrderBy(r => r.CheckInUtc).ToListAsync(cancellationToken);

    // SELECT COUNT(*) ... WHERE Date = @date  (uses the Date index; one number travels, not 5,000 rows)
    public Task<int> CountDayAsync(DateOnly date, CancellationToken cancellationToken = default) =>
        db.Records.CountAsync(r => r.Date == date, cancellationToken);

    public async Task<IReadOnlyList<AttendanceRecord>> GetHistoryAsync(Guid employeeId, DateOnly from, DateOnly to, CancellationToken cancellationToken = default) =>
        await db.Records.AsNoTracking()
            .Where(r => r.EmployeeId == employeeId && r.Date >= from && r.Date <= to)
            .OrderBy(r => r.Date)
            .ToListAsync(cancellationToken);

    public async Task AddAsync(AttendanceRecord record, CancellationToken cancellationToken = default)
    {
        db.Records.Add(record);
        await db.SaveChangesAsync(cancellationToken);
    }

    public async Task UpdateAsync(AttendanceRecord record, CancellationToken cancellationToken = default)
    {
        db.Records.Update(record);
        await db.SaveChangesAsync(cancellationToken);
    }
}
