using FluentValidation;

namespace Pumpalica.Api.Features.Push;

public sealed record PushKeys(string P256dh, string Auth);

/// <summary>Same shape as the browser's PushSubscription.toJSON().</summary>
public sealed record SubscribeRequest(string Endpoint, PushKeys Keys);

public sealed record UnsubscribeRequest(string Endpoint);

public sealed record TestPushResponse(int Devices, int Sent, int Removed, IReadOnlyList<string> Errors);


public sealed class SubscribeRequestValidator : AbstractValidator<SubscribeRequest>
{
    public SubscribeRequestValidator()
    {
        RuleFor(x => x.Endpoint).NotEmpty().MaximumLength(1000)
            .Must(e => Uri.TryCreate(e, UriKind.Absolute, out var uri) && uri.Scheme == Uri.UriSchemeHttps)
            .WithMessage("Endpoint mora biti https URL.");
        RuleFor(x => x.Keys).NotNull();
        RuleFor(x => x.Keys.P256dh).NotEmpty().MaximumLength(200).When(x => x.Keys is not null);
        RuleFor(x => x.Keys.Auth).NotEmpty().MaximumLength(100).When(x => x.Keys is not null);
    }
}

public sealed class UnsubscribeRequestValidator : AbstractValidator<UnsubscribeRequest>
{
    public UnsubscribeRequestValidator() => RuleFor(x => x.Endpoint).NotEmpty();
}
