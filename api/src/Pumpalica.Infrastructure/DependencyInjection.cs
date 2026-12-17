using Pumpalica.Application.Abstractions;
using Pumpalica.Application.Common;
using Pumpalica.Application.Features.Auth;
using Pumpalica.Application.Features.Groups;
using Pumpalica.Application.Features.Invitations;
using Pumpalica.Application.Features.Leaderboards;
using Pumpalica.Application.Features.Lifecycle;
using Pumpalica.Application.Features.Push;
using Pumpalica.Application.Features.Submissions;
using Pumpalica.Application.Features.Users;
using Pumpalica.Application.Features.Weeks;
using Pumpalica.Infrastructure.Persistence;
using Pumpalica.Infrastructure.Persistence.Repositories;
using Pumpalica.Infrastructure.Security;
using Pumpalica.Infrastructure.Stubs;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace Pumpalica.Infrastructure;

public static class DependencyInjection
{
    public static IServiceCollection AddInfrastructure(this IServiceCollection services, IConfiguration configuration)
    {
        services.AddDbContext<PumpalicaDbContext>(options =>
            options.UseSqlServer(
                configuration.GetConnectionString("Database"),
                sql => sql.EnableRetryOnFailure()));
        services.AddScoped<IUnitOfWork>(sp => sp.GetRequiredService<PumpalicaDbContext>());

        services.AddRepositories();
        services.AddSecurity(configuration);
        services.AddIntegrationStubs();

        return services;
    }

    private static void AddRepositories(this IServiceCollection services)
    {
        services.AddScoped<IMembershipRepository, MembershipRepository>();
        services.AddScoped<IAuthRepository, AuthRepository>();
        services.AddScoped<IUserRepository, UserRepository>();
        services.AddScoped<IGroupRepository, GroupRepository>();
        services.AddScoped<IInvitationRepository, InvitationRepository>();
        services.AddScoped<IWeekRepository, WeekRepository>();
        services.AddScoped<ISubmissionRepository, SubmissionRepository>();
        services.AddScoped<ILeaderboardRepository, LeaderboardRepository>();
        services.AddScoped<IPushSubscriptionRepository, PushSubscriptionRepository>();
        services.AddScoped<ILifecycleRepository, LifecycleRepository>();
    }

    private static void AddSecurity(this IServiceCollection services, IConfiguration configuration)
    {
        services.AddOptions<JwtOptions>()
            .Bind(configuration.GetSection(JwtOptions.SectionName))
            .Validate(o => o.SigningKey.Length >= 32, "Jwt:SigningKey must be at least 32 characters.")
            .ValidateOnStart();

        services.AddSingleton<IPasswordHasher, Pbkdf2PasswordHasher>();
        services.AddSingleton<ISecureTokenGenerator, SecureTokenGenerator>();
        services.AddSingleton<IAccessTokenProvider, JwtAccessTokenProvider>();
    }

    /// <summary>E-mail, push and video storage are stubs for now; real implementations come next.</summary>
    private static void AddIntegrationStubs(this IServiceCollection services)
    {
        services.AddSingleton<IEmailSender, LoggingEmailSender>();
        services.AddSingleton<INotificationPublisher, LoggingNotificationPublisher>();
        services.AddSingleton<IVideoStorage, FakeVideoStorage>();
    }
}
