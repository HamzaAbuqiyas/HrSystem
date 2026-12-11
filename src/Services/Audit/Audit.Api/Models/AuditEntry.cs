namespace Audit.Api.Models;

// One row per integration event that happened anywhere in the system: WHAT, WHEN, ABOUT WHOM.
// Append-only: an audit trail is never edited.
public class AuditEntry
{
    public Guid Id { get; set; }                 // = the event's own Id -> the same event twice is stored once
    public string EventType { get; set; } = string.Empty;
    public string Source { get; set; } = string.Empty;
    public DateTime OccurredOnUtc { get; set; }
    public Guid? EmployeeId { get; set; }        // the person concerned (if any)
    public string Summary { get; set; } = string.Empty;          // for HR (admin audit page)
    public string? EmployeeMessage { get; set; }                  // for the employee (notification bell), null = not shown
    public string PayloadJson { get; set; } = string.Empty;
}
