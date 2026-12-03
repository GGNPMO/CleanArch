using CleanArch.Application.Abstractions;
using Microsoft.Extensions.Logging;

namespace CleanArch.Infrastructure.Services;

/// <summary>
/// Demo email sender that writes to the log instead of sending real mail.
/// A real version would call SMTP, SendGrid, etc. The Application layer would not change.
/// </summary>
public sealed class LoggingEmailService(ILogger<LoggingEmailService> logger) : IEmailService
{
    public Task SendAsync(string to, string subject, string body, CancellationToken cancellationToken = default)
    {
        logger.LogInformation("EMAIL to {To} | {Subject} | {Body}", to, subject, body);
        return Task.CompletedTask;
    }
}
