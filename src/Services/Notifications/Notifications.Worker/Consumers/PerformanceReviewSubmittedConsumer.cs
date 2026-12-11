using BuildingBlocks.Messaging.Events;
using MassTransit;
using Notifications.Worker.Clients;
using Notifications.Worker.Senders;

namespace Notifications.Worker.Consumers;

// "Your manager submitted your review" -> email the employee (no rating in the email: they read it in the app).
public class PerformanceReviewSubmittedConsumer(IEmployeesApi employeesApi, INotificationSender sender)
    : IConsumer<PerformanceReviewSubmittedIntegrationEvent>
{
    public async Task Consume(ConsumeContext<PerformanceReviewSubmittedIntegrationEvent> context)
    {
        var review = context.Message;
        var employee = await employeesApi.GetEmployeeAsync(review.EmployeeId, context.CancellationToken);

        await sender.SendAsync(employee.Email, $"Your Q{review.Quarter} {review.Year} performance review is ready 📝",
            $"Hi {employee.FirstName}, {review.ReviewerName} submitted your performance review for Q{review.Quarter} {review.Year}. " +
            "Open HrSystem > Reviews to read it and acknowledge it.",
            context.CancellationToken);
    }
}
