using Microsoft.Extensions.Logging;

namespace BuildingBlocks.Email;

// The consumers only know this interface. Today it logs; tomorrow it could send real emails (SMTP, SendGrid...).
public interface INotificationSender
{
    // linkUrl/linkText: the button in the email (default: "Open HrSystem" -> the app).
    Task SendAsync(string toEmail, string subject, string body, CancellationToken cancellationToken = default) =>
        SendAsync(toEmail, subject, body, null, null, cancellationToken);

    Task SendAsync(string toEmail, string subject, string body, string? linkUrl, string? linkText, CancellationToken cancellationToken = default);
}

// Email STUB: writes the email to the log instead of sending it.
public class LogNotificationSender(ILogger<LogNotificationSender> logger) : INotificationSender
{
    public Task SendAsync(string toEmail, string subject, string body, string? linkUrl, string? linkText, CancellationToken cancellationToken = default)
    {
        // The link is NOT logged: for a password reset it is a secret (anyone with it can set the password).
        logger.LogInformation("📧 EMAIL to {To} | {Subject} | {Body}", toEmail, subject, body);
        return Task.CompletedTask;
    }
}
