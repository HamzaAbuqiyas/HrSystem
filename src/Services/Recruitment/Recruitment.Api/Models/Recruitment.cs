namespace Recruitment.Api.Models;

public enum EmploymentType { FullTime, PartTime, Contract, Internship }
public enum JobStatus { Open, Closed }

// The hiring PIPELINE, in order. A candidate moves forward; Hired and Rejected are final.
public enum CandidateStage { Applied, Screening, Interview, Offer, Hired, Rejected }

public class JobOpening
{
    public Guid Id { get; set; }
    public string Title { get; set; } = string.Empty;
    public Guid DepartmentId { get; set; }
    public string DepartmentName { get; set; } = string.Empty;
    public string Location { get; set; } = string.Empty;
    public EmploymentType EmploymentType { get; set; }
    public string Description { get; set; } = string.Empty;
    public decimal? SalaryMin { get; set; }
    public decimal? SalaryMax { get; set; }
    public JobStatus Status { get; set; } = JobStatus.Open;
    public DateTime CreatedAtUtc { get; set; }
    public string CreatedBy { get; set; } = string.Empty;
    public List<Candidate> Candidates { get; set; } = [];
}

public class Candidate
{
    public Guid Id { get; set; }
    public Guid JobOpeningId { get; set; }
    public JobOpening? JobOpening { get; set; }
    public string FullName { get; set; } = string.Empty;
    public string Email { get; set; } = string.Empty;
    public string? Phone { get; set; }
    public string? CoverLetter { get; set; }
    public CandidateStage Stage { get; set; } = CandidateStage.Applied;
    public int? Rating { get; set; }
    public string? Notes { get; set; }
    public DateTime AppliedAtUtc { get; set; }
    public DateTime StageChangedAtUtc { get; set; }
    public Guid? HiredEmployeeId { get; set; }

    public bool IsFinal => Stage is CandidateStage.Hired or CandidateStage.Rejected;

    // Pipeline rule: forward only (or Rejected), never back, never out of a final stage, Hired only through "hire".
    public string? CanMoveTo(CandidateStage next) => next switch
    {
        _ when IsFinal => "This candidate is already hired or rejected.",
        CandidateStage.Hired => "Use 'Hire' to hire a candidate (it creates the employee).",
        CandidateStage.Rejected => null,
        _ when next <= Stage => "A candidate can only move forward in the pipeline.",
        _ => null
    };
}
