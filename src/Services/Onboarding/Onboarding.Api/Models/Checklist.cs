namespace Onboarding.Api.Models;

public enum ChecklistKind { Onboarding, Offboarding }
public enum TaskOwner { HR, IT, Manager, Employee }

// A reusable line of a checklist ("IT: prepare laptop, 1 day before the start date"). HR edits these.
public class TemplateTask
{
    public Guid Id { get; set; }
    public ChecklistKind Kind { get; set; }
    public string Title { get; set; } = string.Empty;
    public TaskOwner Owner { get; set; }
    public int DueOffsetDays { get; set; }   // relative to the start date (onboarding) or the leaving date (offboarding)
    public int SortOrder { get; set; }
}

// One person's checklist, COPIED from the templates when the event arrived (later template edits don't change it).
public class Checklist
{
    public Guid Id { get; set; }
    public Guid SourceEventId { get; set; }  // the integration event that created it -> the same event twice creates one checklist
    public Guid EmployeeId { get; set; }
    public string EmployeeName { get; set; } = string.Empty;
    public ChecklistKind Kind { get; set; }
    public DateOnly StartDate { get; set; }
    public DateTime CreatedAtUtc { get; set; }
    public DateTime? CompletedAtUtc { get; set; }
    public List<ChecklistTask> Tasks { get; set; } = [];

    public int Progress => Tasks.Count == 0 ? 100 : Tasks.Count(t => t.DoneAtUtc != null) * 100 / Tasks.Count;
}

public class ChecklistTask
{
    public Guid Id { get; set; }
    public Guid ChecklistId { get; set; }
    public string Title { get; set; } = string.Empty;
    public TaskOwner Owner { get; set; }
    public DateOnly DueDate { get; set; }
    public DateTime? DoneAtUtc { get; set; }
    public string? DoneBy { get; set; }
    public int SortOrder { get; set; }
}
