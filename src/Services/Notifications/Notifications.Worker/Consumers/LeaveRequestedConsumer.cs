using BuildingBlocks.Messaging.Events;
using MassTransit;
using Notifications.Worker.Clients;
using Notifications.Worker.Senders;

namespace Notifications.Worker.Consumers;

// "Leave requested" -> email the employee's MANAGER so they can approve it.
// The event only has the EmployeeId, so we ask the Employees API (Refit) for the details.
public class LeaveRequestedConsumer(IEmployeesApi employeesApi, INotificationSender sender, ILogger<LeaveRequestedConsumer> logger)
    : IConsumer<LeaveRequestedIntegrationEvent>
{
    public async Task Consume(ConsumeContext<LeaveRequestedIntegrationEvent> context)
    {
        var leave = context.Message;
        var employee = await employeesApi.GetEmployeeAsync(leave.EmployeeId, context.CancellationToken);

        if (employee.ManagerId is null)
        {
            logger.LogInformation("{Employee} has no manager: nobody to notify", employee.FullName);
            return;
        }

        var manager = await employeesApi.GetEmployeeAsync(employee.ManagerId.Value, context.CancellationToken);

        await sender.SendAsync(manager.Email, "A leave request needs your approval",
            $"{employee.FullName} asked for {leave.LeaveType} leave from {leave.StartDate:yyyy-MM-dd} to {leave.EndDate:yyyy-MM-dd}.",
            context.CancellationToken);
    }
}
