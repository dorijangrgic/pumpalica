using FluentValidation;
using Pumpalica.Api.Common;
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

/// <summary>Registers every slice: its service, its repository and its validators, plus their endpoints.</summary>
public static class FeatureRegistration
{
    public static IServiceCollection AddFeatures(this IServiceCollection services)
    {
        services.AddValidatorsFromAssembly(typeof(FeatureRegistration).Assembly, includeInternalTypes: true);
        services.AddScoped<IMembershipRepository, MembershipRepository>();

        services.AddScoped<IAuthService, AuthService>().AddScoped<IAuthRepository, AuthRepository>();
        services.AddScoped<IUserService, UserService>().AddScoped<IUserRepository, UserRepository>();
        services.AddScoped<IGroupService, GroupService>().AddScoped<IGroupRepository, GroupRepository>();
        services.AddScoped<IInvitationService, InvitationService>().AddScoped<IInvitationRepository, InvitationRepository>();
        services.AddScoped<IWeekService, WeekService>().AddScoped<IWeekRepository, WeekRepository>();
        services.AddScoped<ISubmissionService, SubmissionService>().AddScoped<ISubmissionRepository, SubmissionRepository>();
        services.AddScoped<ILeaderboardService, LeaderboardService>().AddScoped<ILeaderboardRepository, LeaderboardRepository>();
        services.AddScoped<IPushSubscriptionService, PushSubscriptionService>().AddScoped<IPushSubscriptionRepository, PushSubscriptionRepository>();
        services.AddScoped<IWeekLifecycleService, WeekLifecycleService>().AddScoped<ILifecycleRepository, LifecycleRepository>();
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
