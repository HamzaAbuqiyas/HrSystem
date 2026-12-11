namespace Development.Api.Models;

// ---------- Goals (OKR style) ----------
// A goal = an Objective ("Improve API speed") measured by Key Results ("p95 latency: 800 -> 200 ms").
public class Goal
{
    public Guid Id { get; set; }
    public Guid EmployeeId { get; set; }
    public string Title { get; set; } = string.Empty;
    public string? Description { get; set; }
    public int Year { get; set; }
    public int Quarter { get; set; }
    public DateTime CreatedAtUtc { get; set; }
    public string CreatedBy { get; set; } = string.Empty;
    public List<KeyResult> KeyResults { get; set; } = [];

    // Progress of the goal = average progress of its key results (0-100).
    public int Progress => KeyResults.Count == 0 ? 0 : (int)Math.Round(KeyResults.Average(k => k.Progress));
}

public class KeyResult
{
    public Guid Id { get; set; }
    public Guid GoalId { get; set; }
    public string Title { get; set; } = string.Empty;
    public decimal Start { get; set; }
    public decimal Target { get; set; }
    public decimal Current { get; set; }
    public string? Unit { get; set; }

    // Works in both directions: "increase sales 0 -> 100" and "reduce bugs 40 -> 10".
    public double Progress => Target == Start ? (Current == Target ? 100 : 0)
        : Math.Clamp((double)((Current - Start) / (Target - Start)) * 100, 0, 100);
}

// ---------- Training ----------
public enum CourseCategory { Compliance, Technical, Leadership, SoftSkills, Safety }
public enum EnrollmentStatus { Assigned, Completed }

public class Course
{
    public Guid Id { get; set; }
    public string Title { get; set; } = string.Empty;
    public string Description { get; set; } = string.Empty;
    public CourseCategory Category { get; set; }
    public string Provider { get; set; } = string.Empty;
    public decimal DurationHours { get; set; }
    public bool Mandatory { get; set; }          // everybody must have it (compliance)
    public int? ValidityMonths { get; set; }     // the certificate expires (e.g. fire safety: 12 months)
    public bool IsActive { get; set; } = true;
}

public class Enrollment
{
    public Guid Id { get; set; }
    public Guid CourseId { get; set; }
    public Course? Course { get; set; }
    public Guid EmployeeId { get; set; }
    public string EmployeeName { get; set; } = string.Empty;
    public EnrollmentStatus Status { get; set; }
    public DateOnly? DueDate { get; set; }
    public DateTime AssignedAtUtc { get; set; }
    public DateTime? CompletedAtUtc { get; set; }
    public DateOnly? ExpiresOn { get; set; }
}
