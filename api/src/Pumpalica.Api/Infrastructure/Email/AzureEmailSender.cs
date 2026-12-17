using Azure;
using Azure.Communication.Email;
using Microsoft.Extensions.Options;
using Pumpalica.Api.Common.Abstractions;

namespace Pumpalica.Api.Infrastructure.Email;

/// <summary>Sends e-mails through Azure Communication Services Email.</summary>
internal sealed class AzureEmailSender(
    EmailClient client,
    IOptions<EmailOptions> options,
    ILogger<AzureEmailSender> logger) : IEmailSender
{
    private readonly string _senderAddress = options.Value.SenderAddress;

    public async Task SendAsync(Common.Abstractions.EmailMessage message, CancellationToken cancellationToken = default)
    {
        var email = new Azure.Communication.Email.EmailMessage(
            _senderAddress,
            message.To,
            new EmailContent(message.Subject)
            {
                Html = EmailLayout.Wrap(message.HtmlBody),
                PlainText = message.PlainTextBody
            });

        try
        {
            // WaitUntil.Started: ACS queues the e-mail and delivers it in the background, so the request is not held up.
            var operation = await client.SendAsync(WaitUntil.Started, email, cancellationToken);
            logger.LogInformation("E-mail '{Subject}' queued for delivery, operation {OperationId}", message.Subject, operation.Id);
        }
        catch (RequestFailedException ex)
        {
            // What the e-mail is about is already saved and every e-mail can be requested again
            // (resend confirmation, forgot password, new invitation), so a failed send must not fail the request.
            logger.LogError(ex, "Sending e-mail '{Subject}' failed: {ErrorCode}", message.Subject, ex.ErrorCode);
        }
    }
}
