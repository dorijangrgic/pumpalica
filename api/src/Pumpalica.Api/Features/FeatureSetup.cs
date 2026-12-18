using FluentValidation;
using Pumpalica.Api.Application.Memberships;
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

/// <summary>Registers every slice (services, repositories, validators) and maps its endpoints.</summary>
public static class FeatureSetup
{
    public static IServiceCollection AddFeatures(this IServiceCollection services)
    {
        services.AddValidatorsFromAssemblyContaining(typeof(FeatureSetup), includeInternalTypes: true);

        services.AddScoped<IMembershipRepository, MembershipRepository>();

        services.AddScoped<IAuthRepository, AuthRepository>();
        services.AddScoped<IAuthService, AuthService>();

        services.AddScoped<IUserRepository, UserRepository>();
        services.AddScoped<IUserService, UserService>();

        services.AddScoped<IGroupRepository, GroupRepository>();
        services.AddScoped<IGroupService, GroupService>();

        services.AddScoped<IInvitationRepository, InvitationRepository>();
        services.AddScoped<IInvitationService, InvitationService>();

        services.AddScoped<IWeekRepository, WeekRepository>();
        services.AddScoped<IWeekService, WeekService>();

        services.AddScoped<ISubmissionRepository, SubmissionRepository>();
        services.AddScoped<ISubmissionService, SubmissionService>();

        services.AddScoped<ILeaderboardRepository, LeaderboardRepository>();
        services.AddScoped<ILeaderboardService, LeaderboardService>();

        services.AddScoped<IPushSubscriptionRepository, PushSubscriptionRepository>();
        services.AddScoped<IPushSubscriptionService, PushSubscriptionService>();

        services.AddScoped<ILifecycleRepository, LifecycleRepository>();
        services.AddScoped<IWeekLifecycleService, WeekLifecycleService>();
        services.AddScoped<IDailyReminderService, DailyReminderService>();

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
