using FluentValidation;
using Pumpalica.Api.Features.Auth;
using Pumpalica.Api.Features.Groups;
using Pumpalica.Api.Features.Invitations;
using Pumpalica.Api.Features.Leaderboards;
using Pumpalica.Api.Features.Lifecycle;
using Pumpalica.Api.Features.Push;
using Pumpalica.Api.Features.Submissions;
using Pumpalica.Api.Features.Users;
using Pumpalica.Api.Features.Weeks;

namespace Pumpalica.Api.Features;

/// <summary>Registers every slice (services, repositories and validators by convention) and maps its endpoints.</summary>
public static class FeatureSetup
{
    public static IServiceCollection AddFeatures(this IServiceCollection services)
    {
        services.AddValidatorsFromAssemblyContaining(typeof(FeatureSetup), includeInternalTypes: true);

        // Every *Service and *Repository of a slice (and of Common) is registered as scoped under its interfaces.
        services.Scan(scan => scan
            .FromAssemblyOf<IAuthService>()
            .AddClasses(
                classes => classes
                    .InNamespaces("Pumpalica.Api.Features", "Pumpalica.Api.Common")
                    .Where(type => type.Name.EndsWith("Service") || type.Name.EndsWith("Repository")),
                publicOnly: false)
            .AsImplementedInterfaces()
            .WithScopedLifetime());

        services.AddHostedService<WeekLifecycleWorker>();

        return services;
    }

    public static void MapFeatureEndpoints(this IEndpointRouteBuilder app)
    {
        app.MapAuthEndpoints();
        app.MapUserEndpoints();
        app.MapGroupEndpoints();
        app.MapInvitationEndpoints();
        app.MapWeekEndpoints();
        app.MapSubmissionEndpoints();
        app.MapLeaderboardEndpoints();
        app.MapPushEndpoints();
    }
}
