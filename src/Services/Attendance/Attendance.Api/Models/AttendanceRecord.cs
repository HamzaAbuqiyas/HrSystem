namespace Attendance.Api.Models;

// One row = one employee on one day.
public class AttendanceRecord
{
    public Guid Id { get; set; }
    public Guid EmployeeId { get; set; }
    public DateOnly Date { get; set; }
    public DateTime CheckInUtc { get; set; }
    public DateTime? CheckOutUtc { get; set; }

    public bool IsCheckedOut => CheckOutUtc is not null;

    public double? HoursWorked => CheckOutUtc is null
        ? null
        : Math.Round((CheckOutUtc.Value - CheckInUtc).TotalHours, 2);
}
