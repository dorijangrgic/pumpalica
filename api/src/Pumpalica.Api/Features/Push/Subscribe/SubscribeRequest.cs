namespace Pumpalica.Api.Features.Push.Subscribe;

/// <summary>Same shape as the browser's PushSubscription.toJSON().</summary>
public sealed record SubscribeRequest(string Endpoint, PushKeys Keys);
