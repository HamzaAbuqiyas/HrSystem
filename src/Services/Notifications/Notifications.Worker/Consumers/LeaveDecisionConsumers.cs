using BuildingBlocks.Messaging.Events;
using MassTransit;
using Notifications.Worker.Clients;
using Notifications.Worker.Senders;

namespace Notifications.Worker.Consumers;

// "Leave approved" -> email the employee.
public class LeaveApprovedConsumer(IEmployeesApi employeesApi, INotificationSender sender)
    : IConsumer<LeaveApprovedIntegrationEvent>
{
    public async Task Consume(ConsumeContext<LeaveApprovedIntegrationEvent> context)
    {
        var leave = context.Message;
        var employee = await employeesApi.GetEmployeeAsync(leave.EmployeeId, context.CancellationToken);

        await sender.SendAsync(employee.Email, "Your leave was approved ✅",
            $"Hi {employee.FirstName}, your {leave.LeaveType} leave from {leave.StartDate:yyyy-MM-dd} to {leave.EndDate:yyyy-MM-dd} was approved.",
            context.CancellationToken);
    }
}

// "Leave rejected" -> email the employee.
public class LeaveRejectedConsumer(IEmployeesApi employeesApi, INotificationSender sender)
    : IConsumer<LeaveRejectedIntegrationEvent>
{
    public async Task Consume(ConsumeContext<LeaveRejectedIntegrationEvent> context)
    {
        var leave = context.Message;
        var employee = await employeesApi.GetEmployeeAsync(leave.EmployeeId, context.CancellationToken);

        await sender.SendAsync(employee.Email, "Your leave was rejected",
            $"Hi {employee.FirstName}, your {leave.LeaveType} leave from {leave.StartDate:yyyy-MM-dd} to {leave.EndDate:yyyy-MM-dd} was rejected.",
            context.CancellationToken);
    }
}
