using System.Globalization;
using BuildingBlocks.Messaging.Events;
using MassTransit;
using Notifications.Worker.Clients;
using Notifications.Worker.Senders;

namespace Notifications.Worker.Consumers;

// "Payslip issued" -> email the employee (the amount is in the email, the PDF is in the app).
public class PayslipIssuedConsumer(IEmployeesApi employeesApi, INotificationSender sender)
    : IConsumer<PayslipIssuedIntegrationEvent>
{
    public async Task Consume(ConsumeContext<PayslipIssuedIntegrationEvent> context)
    {
        var payslip = context.Message;
        var employee = await employeesApi.GetEmployeeAsync(payslip.EmployeeId, context.CancellationToken);
        var month = new DateTime(payslip.Year, payslip.Month, 1).ToString("MMMM yyyy", CultureInfo.InvariantCulture);

        await sender.SendAsync(employee.Email, $"Your payslip for {month} is ready 💰",
            $"Hi {employee.FirstName}, your payslip for {month} is ready. Net pay: {payslip.NetPay.ToString("N2", CultureInfo.InvariantCulture)}. " +
            "Download the PDF from HrSystem > Payslips.",
            context.CancellationToken);
    }
}
