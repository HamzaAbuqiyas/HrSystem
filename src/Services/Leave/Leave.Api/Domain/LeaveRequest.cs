namespace Leave.Api.Domain;

public class LeaveRequest
{

    public Guid Id { get; set; }

    public Guid EmployeeId { get; set; }

    public string Type { get; set; } = string.Empty;   // a leave type NAME from LeavePolicy's table (data, not an enum)

    public String Reason { get; set; }=String.Empty;

    public DateOnly StartDate { get; set; }

    public DateOnly EndDate { get; set; }

    public LeaveStatus Status { get; set; } = LeaveStatus.Pending;

    // WORKING days taken (weekends and public holidays don't count). Calculated once, when the leave is requested.
    public int Days { get; set; }


}
