using FluentValidation;
using Pumpalica.Application.Features.Auth;
using Pumpalica.Application.Features.Groups;
using Pumpalica.Application.Features.Invitations;
using Pumpalica.Application.Features.Leaderboards;
using Pumpalica.Application.Features.Lifecycle;
using Pumpalica.Application.Features.Push;
using Pumpalica.Application.Features.Submissions;
using Pumpalica.Application.Features.Users;
using Pumpalica.Application.Features.Weeks;
using Microsoft.Extensions.DependencyInjection;

namespace Pumpalica.Application;

public static class DependencyInjection
{
    public static IServiceCollection AddApplication(this IServiceCollection services)
    {
        services.AddValidatorsFromAssembly(typeof(DependencyInjection).Assembly, includeInternalTypes: true);

        services.AddScoped<IAuthService, AuthService>();
        services.AddScoped<IUserService, UserService>();
        services.AddScoped<IGroupService, GroupService>();
        services.AddScoped<IInvitationService, InvitationService>();
        services.AddScoped<IWeekService, WeekService>();
        services.AddScoped<ISubmissionService, SubmissionService>();
        services.AddScoped<ILeaderboardService, LeaderboardService>();
        services.AddScoped<IPushSubscriptionService, PushSubscriptionService>();
        services.AddScoped<IWeekLifecycleService, WeekLifecycleService>();

        return services;
    }
}
