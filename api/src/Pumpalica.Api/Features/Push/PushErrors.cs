using Pumpalica.Api.Domain.Common;

namespace Pumpalica.Api.Features.Push;

public static class PushErrors
{
    public static readonly Error NotConfigured =
        Error.Conflict("push.not_configured", "Server nema VAPID ključeve, pa ne šalje obavijesti.");
}
