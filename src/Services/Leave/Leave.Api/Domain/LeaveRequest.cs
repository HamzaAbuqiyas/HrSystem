namespace Leave.Api.Domain;

public class LeaveRequest
{

    public Guid Id { get; set; }

    public Guid EmployeeId { get; set; }

    public LeaveType Type { get; set; } 

    public String Reason { get; set; }=String.Empty;

    public DateOnly StartDate { get; set; }

    public DateOnly EndDate { get; set; }

    public LeaveStatus Status { get; set; } = LeaveStatus.Pending;

    // Number of calendar days, both ends included (10th -> 14th = 5 days).
    public int Days => EndDate.DayNumber - StartDate.DayNumber + 1;


}
