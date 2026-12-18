namespace Pumpalica.Api.Application.Notifications;

public sealed record PushMessage(string Title, string Body, string Url, string? Tag = null);
