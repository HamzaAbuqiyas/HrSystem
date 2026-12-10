namespace Notifications.Worker.Senders;

// The consumers only know this interface. Today it logs; tomorrow it could send real emails (SMTP, SendGrid...).
public interface INotificationSender
{
    Task SendAsync(string toEmail, string subject, string body, CancellationToken cancellationToken = default);
}

// Email STUB: writes the email to the log instead of sending it.
public class LogNotificationSender(ILogger<LogNotificationSender> logger) : INotificationSender
{
    public Task SendAsync(string toEmail, string subject, string body, CancellationToken cancellationToken = default)
    {
        logger.LogInformation("📧 EMAIL to {To} | {Subject} | {Body}", toEmail, subject, body);
        return Task.CompletedTask;
    }
}
