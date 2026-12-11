using System.Globalization;
using System.Text.Json;
using Audit.Api.Data;
using Audit.Api.Models;
using BuildingBlocks.Messaging.Events;
using MassTransit;
using Microsoft.EntityFrameworkCore;

namespace Audit.Api.Consumers;

// ONE generic consumer for EVERY integration event type (registered per type in Program.cs, by reflection).
public class AuditConsumer<T>(AuditContext db, ILogger<AuditConsumer<T>> logger) : IConsumer<T> where T : IntegrationEvent
{
    public async Task Consume(ConsumeContext<T> context)
    {
        var e = context.Message;
        if (await db.Entries.AnyAsync(a => a.Id == e.Id, context.CancellationToken))
            return; // duplicate delivery: already recorded

        var (source, employeeId, summary, employeeMessage) = Describe(e);
        db.Entries.Add(new AuditEntry
        {
            Id = e.Id, EventType = typeof(T).Name.Replace("IntegrationEvent", ""), Source = source, OccurredOnUtc = e.OccurredOnUtc,
            EmployeeId = employeeId, Summary = summary, EmployeeMessage = employeeMessage,
            PayloadJson = JsonSerializer.Serialize(e, typeof(T))
        });
        await db.SaveChangesAsync(context.CancellationToken);
        logger.LogInformation("Audit: {Summary}", summary);
    }

    private static string Month(int year, int month) => new DateTime(year, month, 1).ToString("MMMM yyyy", CultureInfo.InvariantCulture);

    // Human text for each event. Unknown future events still get recorded with a default text.
    private static (string Source, Guid? EmployeeId, string Summary, string? EmployeeMessage) Describe(IntegrationEvent e) => e switch
    {
        EmployeeCreatedIntegrationEvent x => ("Employees", x.EmployeeId, $"{x.FirstName} {x.LastName} was hired", "Welcome to the company! 🎉 Your employee profile was created."),
        EmployeeDeactivatedIntegrationEvent x => ("Employees", x.EmployeeId, "An employee was deactivated", null),
        PerformanceReviewSubmittedIntegrationEvent x => ("Employees", x.EmployeeId, $"{x.ReviewerName} submitted a Q{x.Quarter} {x.Year} review",
            $"{x.ReviewerName} submitted your Q{x.Quarter} {x.Year} performance review."),
        LeaveRequestedIntegrationEvent x => ("Leave", x.EmployeeId, $"{x.LeaveType} leave requested ({x.StartDate:yyyy-MM-dd} → {x.EndDate:yyyy-MM-dd})", null),
        LeaveApprovedIntegrationEvent x => ("Leave", x.EmployeeId, $"{x.LeaveType} leave approved ({x.StartDate:yyyy-MM-dd} → {x.EndDate:yyyy-MM-dd})",
            $"Your {x.LeaveType.ToLowerInvariant()} leave from {x.StartDate:MMM d} to {x.EndDate:MMM d} was approved ✅"),
        LeaveRejectedIntegrationEvent x => ("Leave", x.EmployeeId, $"{x.LeaveType} leave rejected ({x.StartDate:yyyy-MM-dd} → {x.EndDate:yyyy-MM-dd})",
            $"Your {x.LeaveType.ToLowerInvariant()} leave from {x.StartDate:MMM d} to {x.EndDate:MMM d} was rejected."),
        PayslipIssuedIntegrationEvent x => ("Payroll", x.EmployeeId, $"Payslip issued for {Month(x.Year, x.Month)}",
            $"Your payslip for {Month(x.Year, x.Month)} is ready 💰"),
        ExpensesReimbursedIntegrationEvent x => ("Payroll", null, $"{x.ClaimIds.Count} expense claim(s) reimbursed in {Month(x.Year, x.Month)} payroll", null),
        ExpenseClaimDecidedIntegrationEvent x => ("Expenses", x.EmployeeId, $"Expense claim {(x.Approved ? "approved" : "rejected")}: {x.Description} ({x.Amount:N2})",
            x.Approved ? $"Your expense claim \"{x.Description}\" ({x.Amount:N2}) was approved and will be paid with your next salary."
                       : $"Your expense claim \"{x.Description}\" was rejected{(x.Reason is null ? "" : $": {x.Reason}")}."),
        CandidateAppliedIntegrationEvent x => ("Recruitment", null, $"{x.FullName} applied for {x.JobTitle}", null),
        TrainingAssignedIntegrationEvent x => ("Development", x.EmployeeId, $"Training assigned: {x.CourseTitle}",
            $"New training for you: \"{x.CourseTitle}\"{(x.Mandatory ? " (mandatory)" : "")}{(x.DueDate is { } d ? $", due {d:MMM d}" : "")}."),
        ChecklistCompletedIntegrationEvent x => ("Onboarding", x.EmployeeId, $"{x.Kind} of {x.EmployeeName} completed",
            x.Kind == "Onboarding" ? "Your onboarding checklist is complete. Welcome aboard! 🚀" : null),
        AnnouncementPublishedIntegrationEvent x => ("Engagement", null, $"Announcement published: {x.Title}", null),
        _ => ("System", null, e.GetType().Name, null)
    };
}

// Puts every AuditConsumer<T> on the SAME queue, "audit-events" (one queue receiving many event types).
public class AuditConsumerDefinition<T> : ConsumerDefinition<AuditConsumer<T>> where T : IntegrationEvent
{
    public AuditConsumerDefinition() => EndpointName = "audit-events";
}
