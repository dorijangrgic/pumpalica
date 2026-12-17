using Microsoft.Extensions.Logging;
using Pumpalica.Api.Common.Abstractions;

namespace Pumpalica.Api.Infrastructure.Email;

/// <summary>Used when Email:ConnectionString is empty (local development): writes e-mails to the log, links included.</summary>
internal sealed class LoggingEmailSender(ILogger<LoggingEmailSender> logger) : IEmailSender
{
    public Task SendAsync(EmailMessage message, CancellationToken cancellationToken = default)
    {
        logger.LogInformation("E-mail to {To}: {Subject}\n{Body}", message.To, message.Subject, message.PlainTextBody);
        return Task.CompletedTask;
    }
}
