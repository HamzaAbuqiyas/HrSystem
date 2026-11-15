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


}
    