using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace BuildingBlocks.Email;

public static class EmailSetup
{
    // Email:Provider = "Log" (default: write to the log) or "Smtp" (really send with MailKit; Docker uses Mailpit).
    public static IServiceCollection AddEmail(this IServiceCollection services, IConfiguration configuration)
    {
        services.Configure<EmailOptions>(configuration.GetSection("Email"));
        if (configuration["Email:Provider"] == "Smtp")
            services.AddSingleton<INotificationSender, SmtpNotificationSender>();
        else
            services.AddSingleton<INotificationSender, LogNotificationSender>();
        return services;
    }
}
