namespace LeavePolicy.Grpc.Models;

// One row per leave type: "Annual leave gives 21 paid days per year". Admins add/edit them: types are DATA.
public class Entitlement
{
    public int Id { get; set; }
    public string LeaveType { get; set; } = string.Empty;
    public int DaysPerYear { get; set; }
    public bool IsPaid { get; set; } = true;     // unpaid days are deducted by Payroll
    public bool IsActive { get; set; } = true;   // switched off = no new requests; never deleted (old leaves use the name)
    public int SortOrder { get; set; }
}

// The work week lives in the database too: one row per weekend day.
public class WeekendDay
{
    public int Id { get; set; }
    public DayOfWeek Day { get; set; }
}
