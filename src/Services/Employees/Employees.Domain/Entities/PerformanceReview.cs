using Employees.Domain.Common;
using Employees.Domain.Events;
using Employees.Domain.Exceptions;
using Employees.Domain.ValueObjects;

namespace Employees.Domain.Entities;

public enum ReviewStatus { Draft, Submitted, Acknowledged }

// A quarterly performance review: a manager rates one employee for one quarter.
// Its OWN aggregate (not inside Employee): it has its own life cycle, and an employee has many reviews.
// It points to the employee by ID only (aggregates reference each other by ID, never by object).
//
// Life cycle:  Draft (manager writes) -> Submitted (employee can see it) -> Acknowledged (employee read + commented)
public class PerformanceReview : AggregateRoot
{
    public const int MinRating = 1;
    public const int MaxRating = 5;
    public const int TextMaxLength = 2000;

    public Guid Id { get; private set; }
    public EmployeeId EmployeeId { get; private set; }
    public EmployeeId? ReviewerId { get; private set; }   // null when written by an admin without an employee record
    public string ReviewerName { get; private set; } = string.Empty;
    public int Year { get; private set; }
    public int Quarter { get; private set; }
    public int? Rating { get; private set; }
    public string Strengths { get; private set; } = string.Empty;
    public string Improvements { get; private set; } = string.Empty;
    public string Goals { get; private set; } = string.Empty;
    public ReviewStatus Status { get; private set; }
    public string? EmployeeComment { get; private set; }
    public DateTime CreatedAtUtc { get; private set; }
    public DateTime? SubmittedAtUtc { get; private set; }
    public DateTime? AcknowledgedAtUtc { get; private set; }

    private PerformanceReview() { } // for EF Core

    public static PerformanceReview Start(EmployeeId employeeId, EmployeeId? reviewerId, string reviewerName, int year, int quarter, DateTime nowUtc)
    {
        if (quarter is < 1 or > 4)
            throw new DomainException("Quarter must be between 1 and 4.");
        if (year < 2000 || year > nowUtc.Year + 1)
            throw new DomainException("Invalid review year.");
        if (reviewerId == employeeId)
            throw new DomainException("You can't review yourself.");

        return new PerformanceReview
        {
            Id = Guid.NewGuid(), EmployeeId = employeeId, ReviewerId = reviewerId, ReviewerName = reviewerName.Trim(),
            Year = year, Quarter = quarter, Status = ReviewStatus.Draft, CreatedAtUtc = nowUtc
        };
    }

    public void Write(int? rating, string? strengths, string? improvements, string? goals)
    {
        if (Status != ReviewStatus.Draft)
            throw new DomainException("A submitted review can't be changed.");
        if (rating is not null && (rating < MinRating || rating > MaxRating))
            throw new DomainException($"Rating must be between {MinRating} and {MaxRating}.");

        Rating = rating;
        Strengths = Clean(strengths);
        Improvements = Clean(improvements);
        Goals = Clean(goals);
    }

    // After this, the employee can see it, and it can't be edited any more.
    public void Submit(DateTime nowUtc)
    {
        if (Status != ReviewStatus.Draft)
            throw new DomainException("This review was already submitted.");
        if (Rating is null || string.IsNullOrWhiteSpace(Strengths))
            throw new DomainException("A rating and the strengths are required before submitting.");

        Status = ReviewStatus.Submitted;
        SubmittedAtUtc = nowUtc;
        AddDomainEvent(new PerformanceReviewSubmitted(Id, EmployeeId, Year, Quarter, Rating.Value, ReviewerName));
    }

    // The employee says "I read it" (and can answer).
    public void Acknowledge(string? comment, DateTime nowUtc)
    {
        if (Status != ReviewStatus.Submitted)
            throw new DomainException("Only a submitted review can be acknowledged.");

        EmployeeComment = string.IsNullOrWhiteSpace(comment) ? null : Clean(comment);
        Status = ReviewStatus.Acknowledged;
        AcknowledgedAtUtc = nowUtc;
    }

    private static string Clean(string? text)
    {
        var value = (text ?? string.Empty).Trim();
        if (value.Length > TextMaxLength)
            throw new DomainException($"Text can't be longer than {TextMaxLength} characters.");
        return value;
    }
}
