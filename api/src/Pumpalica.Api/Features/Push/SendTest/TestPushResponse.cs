using Pumpalica.Api.Application.Notifications;


namespace Pumpalica.Api.Features.Push.SendTest;

public sealed record TestPushResponse(int Devices, int Sent, int Removed, IReadOnlyList<string> Errors)
{
    public static TestPushResponse From(PushDeliveryReport report) =>
        new(report.Subscriptions, report.Sent, report.Removed, report.Errors);
}
