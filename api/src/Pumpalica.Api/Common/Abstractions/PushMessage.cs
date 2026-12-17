namespace Pumpalica.Api.Common.Abstractions;

public sealed record PushMessage(string Title, string Body, string Url, string? Tag = null);
