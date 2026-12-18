namespace Pumpalica.Api.Application.Email;

public sealed record EmailMessage(string To, string Subject, string HtmlBody, string PlainTextBody);
