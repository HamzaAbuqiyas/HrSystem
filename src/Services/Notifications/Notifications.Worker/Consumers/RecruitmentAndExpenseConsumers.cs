using BuildingBlocks.Messaging.Events;
using MassTransit;
using Notifications.Worker.Clients;
using Notifications.Worker.Senders;

namespace Notifications.Worker.Consumers;

// A candidate is NOT an employee: their email is inside the event, no call to Employees needed.
public class CandidateAppliedConsumer(INotificationSender sender) : IConsumer<CandidateAppliedIntegrationEvent>
{
    public Task Consume(ConsumeContext<CandidateAppliedIntegrationEvent> context)
    {
        var c = context.Message;
        return sender.SendAsync(c.Email, $"We received your application: {c.JobTitle}",
            $"Hi {c.FullName}, thank you for applying for the {c.JobTitle} position. Our team will review your application and contact you soon.",
            context.CancellationToken);
    }
}

public class ExpenseClaimDecidedConsumer(IEmployeesApi employeesApi, INotificationSender sender) : IConsumer<ExpenseClaimDecidedIntegrationEvent>
{
    public async Task Consume(ConsumeContext<ExpenseClaimDecidedIntegrationEvent> context)
    {
        var claim = context.Message;
        var employee = await employeesApi.GetEmployeeAsync(claim.EmployeeId, context.CancellationToken);
        var body = claim.Approved
            ? $"Hi {employee.FirstName}, your expense claim \"{claim.Description}\" ({claim.Amount:N2}) was approved. It will be paid with your next salary."
            : $"Hi {employee.FirstName}, your expense claim \"{claim.Description}\" was rejected.{(claim.Reason is null ? "" : $" Reason: {claim.Reason}")}";
        await sender.SendAsync(employee.Email, claim.Approved ? "Expense claim approved ✅" : "Expense claim rejected", body, context.CancellationToken);
    }
}

public class TrainingAssignedConsumer(IEmployeesApi employeesApi, INotificationSender sender) : IConsumer<TrainingAssignedIntegrationEvent>
{
    public async Task Consume(ConsumeContext<TrainingAssignedIntegrationEvent> context)
    {
        var t = context.Message;
        var employee = await employeesApi.GetEmployeeAsync(t.EmployeeId, context.CancellationToken);
        var due = t.DueDate is { } d ? $" Please complete it by {d:MMMM d, yyyy}." : "";
        await sender.SendAsync(employee.Email, $"New training: {t.CourseTitle}",
            $"Hi {employee.FirstName}, the course \"{t.CourseTitle}\" was assigned to you{(t.Mandatory ? " (mandatory)" : "")}.{due} Open Training in HrSystem to start.",
            context.CancellationToken);
    }
}
