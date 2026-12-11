using System.Text;
using System.Threading.Channels;
using BuildingBlocks.Email;
using Identity.Api.Models;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.WebUtilities;
using Microsoft.Extensions.Options;

namespace Identity.Api.Services;

// "Forgot password" requests wait here. The endpoint only drops the email into this queue and answers at once:
// same answer AND same speed whether the account exists or not (no user enumeration, even by timing).
public class PasswordResetQueue
{
    private readonly Channel<string> _channel = Channel.CreateBounded<string>(new BoundedChannelOptions(100)
    {
        FullMode = BoundedChannelFullMode.DropWrite // under a flood: drop requests instead of growing memory
    });

    public bool Enqueue(string email) => _channel.Writer.TryWrite(email);
    public IAsyncEnumerable<string> ReadAllAsync(CancellationToken ct) => _channel.Reader.ReadAllAsync(ct);
}

// Works through the queue: finds the user, makes a one-time token, emails the link.
public class PasswordResetMailer(PasswordResetQueue queue, IServiceScopeFactory scopes, INotificationSender email,
    IOptions<EmailOptions> emailOptions, ILogger<PasswordResetMailer> logger) : BackgroundService
{
    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        await foreach (var address in queue.ReadAllAsync(stoppingToken))
        {
            try
            {
                await SendAsync(address, stoppingToken);
            }
            catch (Exception ex) when (ex is not OperationCanceledException)
            {
                // Never crash the loop: one bad email must not stop the next ones. The user can simply ask again.
                logger.LogError(ex, "Password reset email failed");
            }
        }
    }

    private async Task SendAsync(string address, CancellationToken ct)
    {
        // UserManager is scoped (uses the DbContext): a BackgroundService is a singleton, so it opens its own scope.
        using var scope = scopes.CreateScope();
        var users = scope.ServiceProvider.GetRequiredService<UserManager<ApplicationUser>>();

        var user = await users.FindByEmailAsync(address);
        if (user is null)
        {
            logger.LogInformation("Password reset asked for an unknown email: nothing sent");
            return; // the caller already got the same "check your inbox" answer
        }

        // Identity's token: signed with the data-protection keys and bound to the user's SECURITY STAMP.
        // Resetting the password changes the stamp -> this token (and any older one) stops working: one-time use.
        var token = await users.GeneratePasswordResetTokenAsync(user);
        var urlToken = WebEncoders.Base64UrlEncode(Encoding.UTF8.GetBytes(token)); // safe inside a URL

        var link = QueryHelpers.AddQueryString($"{emailOptions.Value.AppUrl}/reset-password",
            new Dictionary<string, string?> { ["email"] = user.Email, ["token"] = urlToken });

        await email.SendAsync(user.Email!, "Reset your HrSystem password",
            "Someone (hopefully you) asked to reset your password. The link works once and expires in 1 hour. " +
            "If it wasn't you, ignore this email: your password stays the same.",
            link, "Set a new password", ct);
    }
}
