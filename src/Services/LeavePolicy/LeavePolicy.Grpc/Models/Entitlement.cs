namespace LeavePolicy.Grpc.Models;

// One row per leave type: "Annual leave gives 21 days per year".
public class Entitlement
{
    public int Id { get; set; }
    public string LeaveType { get; set; } = string.Empty;
    public int DaysPerYear { get; set; }
}
