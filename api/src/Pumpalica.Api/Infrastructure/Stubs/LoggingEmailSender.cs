using Microsoft.Extensions.Logging;
using Pumpalica.Api.Common.Abstractions;

namespace Pumpalica.Api.Infrastructure.Stubs;

/// <summary>Development stand-in: writes e-mails to the log (links included) instead of sending them.</summary>
internal sealed class LoggingEmailSender(ILogger<LoggingEmailSender> logger) : IEmailSender
{
    public Task SendAsync(EmailMessage message, CancellationToken cancellationToken = default)
    {
        logger.LogInformation("E-mail to {To}: {Subject}\n{Body}", message.To, message.Subject, message.PlainTextBody);
        return Task.CompletedTask;
    }
}
