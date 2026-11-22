using Microsoft.Extensions.Options;

namespace PracticeApi.Services;

public class EmailOptions
{
    public string From { get; set; } = "noreply@example.com";
}

public interface IEmailSender
{
    Task SendAsync(string to, string subject, string body);
}

// Registered as a singleton, so it must be thread-safe and must not depend on scoped services.
public class ConsoleEmailSender(IOptions<EmailOptions> options, ILogger<ConsoleEmailSender> logger)
    : IEmailSender
{
    private readonly string _from = options.Value.From;

    public Task SendAsync(string to, string subject, string body)
    {
        logger.LogInformation("EMAIL from {From} to {To}: {Subject} - {Body}", _from, to, subject, body);
        return Task.CompletedTask;
    }
}
