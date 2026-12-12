using Attendance.Api.Models;

namespace Attendance.Api.Repositories;

public interface IAttendanceRepository
{
    Task<AttendanceRecord?> GetForDayAsync(Guid employeeId, DateOnly date, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<AttendanceRecord>> GetDayAsync(DateOnly date, CancellationToken cancellationToken = default);
    Task<int> CountDayAsync(DateOnly date, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<AttendanceRecord>> GetHistoryAsync(Guid employeeId, DateOnly from, DateOnly to, CancellationToken cancellationToken = default);
    Task AddAsync(AttendanceRecord record, CancellationToken cancellationToken = default);
    Task UpdateAsync(AttendanceRecord record, CancellationToken cancellationToken = default);
}
