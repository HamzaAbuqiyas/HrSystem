using Employees.Application.Data;
using Employees.Domain.Entities;
using Employees.Domain.ValueObjects;
using Microsoft.EntityFrameworkCore;

namespace Employees.Application.Reviews;

// WHO is asking (built by the controller from the JWT). The rules below need it.
public record ReviewCaller(Guid? EmployeeId, string Email, bool IsAdmin);

public record ReviewDto(
    Guid Id, Guid EmployeeId, string EmployeeName, string ReviewerName, int Year, int Quarter, int? Rating,
    string Strengths, string Improvements, string Goals, string Status, string? EmployeeComment,
    DateTime CreatedAtUtc, DateTime? SubmittedAtUtc, DateTime? AcknowledgedAtUtc);

public static class ReviewAccess
{
    // Write (start / edit / submit): an admin, or the DIRECT manager of the employee.
    public static bool CanWrite(ReviewCaller caller, Employee employee) =>
        caller.IsAdmin || (caller.EmployeeId is not null && employee.ManagerId?.Value == caller.EmployeeId);

    // Read: the writers, or the employee themself once it's submitted (drafts stay private).
    public static bool CanRead(ReviewCaller caller, PerformanceReview review, Employee employee) =>
        CanWrite(caller, employee)
        || (caller.EmployeeId == review.EmployeeId.Value && review.Status != ReviewStatus.Draft);

    // Loads the review + the employee it is about (both needed for the rules).
    public static async Task<(PerformanceReview Review, Employee Employee)?> LoadAsync(IApplicationDbContext db, Guid id, CancellationToken ct)
    {
        var review = await db.PerformanceReviews.FirstOrDefaultAsync(r => r.Id == id, ct);
        if (review is null)
            return null;
        var employee = await db.Employees.FirstAsync(e => e.Id == review.EmployeeId, ct);
        return (review, employee);
    }

    public static ReviewDto ToDto(PerformanceReview r, string employeeName) => new(
        r.Id, r.EmployeeId.Value, employeeName, r.ReviewerName, r.Year, r.Quarter, r.Rating, r.Strengths, r.Improvements, r.Goals,
        r.Status.ToString(), r.EmployeeComment, r.CreatedAtUtc, r.SubmittedAtUtc, r.AcknowledgedAtUtc);

    public static ReviewDto ToDto(PerformanceReview r, Employee e) => ToDto(r, $"{e.FirstName} {e.LastName}");
}
