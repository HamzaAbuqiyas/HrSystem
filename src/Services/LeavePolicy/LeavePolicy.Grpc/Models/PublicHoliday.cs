namespace LeavePolicy.Grpc.Models;

// A day off for everybody (does not count as a leave day).
public class PublicHoliday
{
    public int Id { get; set; }
    public DateOnly Date { get; set; }
    public string Name { get; set; } = string.Empty;
}
