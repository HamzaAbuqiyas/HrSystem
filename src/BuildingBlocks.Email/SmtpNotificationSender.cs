using System.Net;
using MailKit.Net.Smtp;
using MailKit.Security;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using MimeKit;

namespace BuildingBlocks.Email;

public class EmailOptions
{
    public string Provider { get; set; } = "Log";          // "Log" (write to the log) or "Smtp" (really send)
    public string SmtpHost { get; set; } = "localhost";
    public int SmtpPort { get; set; } = 1025;
    public bool UseTls { get; set; }                        // true for a real server (Gmail, Outlook, SendGrid SMTP...)
    public string? UserName { get; set; }
    public string? Password { get; set; }                   // User Secrets / .env only
    public string FromAddress { get; set; } = "no-reply@hrsystem.local";
    public string FromName { get; set; } = "HrSystem";
    public string AppUrl { get; set; } = "http://localhost:4200";     // where the UI lives (links in emails)
}

// REAL email with MailKit (the library Microsoft recommends instead of the old System.Net.Mail.SmtpClient).
// Same interface as the log stub: the consumers don't change at all. That's the point of the interface.
public class SmtpNotificationSender(IOptions<EmailOptions> options, ILogger<SmtpNotificationSender> logger) : INotificationSender
{
    public async Task SendAsync(string toEmail, string subject, string body, string? linkUrl, string? linkText, CancellationToken cancellationToken = default)
    {
        var settings = options.Value;

        // MimeKit builds the message: a plain-text part + an HTML part (the mail app picks the one it can show).
        var message = new MimeMessage();
        message.From.Add(new MailboxAddress(settings.FromName, settings.FromAddress));
        message.To.Add(MailboxAddress.Parse(toEmail));
        message.Subject = subject;
        var url = linkUrl ?? settings.AppUrl;
        var text = linkText ?? "Open HrSystem";
        message.Body = new BodyBuilder { TextBody = $"{body}\n\n{text}: {url}", HtmlBody = Html(subject, body, url, text) }.ToMessageBody();

        // MailKit sends it. A new connection per email is fine for a few emails; a busy system would reuse one.
        using var client = new SmtpClient();
        await client.ConnectAsync(settings.SmtpHost, settings.SmtpPort,
            settings.UseTls ? SecureSocketOptions.StartTls : SecureSocketOptions.None, cancellationToken);
        if (!string.IsNullOrEmpty(settings.UserName))
            await client.AuthenticateAsync(settings.UserName, settings.Password, cancellationToken);
        await client.SendAsync(message, cancellationToken);
        await client.DisconnectAsync(true, cancellationToken);

        // If anything above throws, the consumer fails -> MassTransit retries (1s, 3s, 5s).
        logger.LogInformation("📧 Email sent to {To}: {Subject}", toEmail, subject);
    }

    // Text from events goes into HTML: ENCODE it, so a name like "<script>" can't become code.
    private static string Html(string subject, string body, string url, string text) => $"""
        <div style="font-family:Segoe UI,Arial,sans-serif;max-width:560px;margin:auto;border:1px solid #e2e8f0;border-radius:10px;overflow:hidden">
          <div style="background:#1e293b;color:#fff;padding:14px 20px;font-size:18px;font-weight:700">🏢 HrSystem</div>
          <div style="padding:20px;color:#0f172a">
            <h2 style="margin-top:0;font-size:18px">{WebUtility.HtmlEncode(subject)}</h2>
            <p style="line-height:1.5">{WebUtility.HtmlEncode(body)}</p>
            <a href="{WebUtility.HtmlEncode(url)}" style="display:inline-block;margin-top:8px;background:#2563eb;color:#fff;padding:8px 16px;border-radius:6px;text-decoration:none">{WebUtility.HtmlEncode(text)}</a>
          </div>
          <div style="padding:10px 20px;font-size:12px;color:#64748b;background:#f8fafc">Automatic message, please don't reply.</div>
        </div>
        """;
}
