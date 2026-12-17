namespace Pumpalica.Api.Common.Abstractions;

public sealed record EmailMessage(string To, string Subject, string HtmlBody, string PlainTextBody);
