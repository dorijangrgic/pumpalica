using Microsoft.EntityFrameworkCore;
using Pumpalica.Api.Common.Abstractions;
using Pumpalica.Api.Infrastructure.Persistence;
using Pumpalica.Api.Infrastructure.Security;
using Pumpalica.Api.Infrastructure.Stubs;

namespace Pumpalica.Api.Infrastructure;

public static class InfrastructureRegistration
{
    public static IServiceCollection AddInfrastructure(this IServiceCollection services, IConfiguration configuration)
    {
        services.AddDbContext<PumpalicaDbContext>(options =>
            options
                .UseSqlServer(configuration.GetConnectionString("Database"), sql => sql.EnableRetryOnFailure())
                .UseSnakeCaseNamingConvention()
                // Reads are not tracked by default; repositories that change data ask for AsTracking().
                .UseQueryTrackingBehavior(QueryTrackingBehavior.NoTracking));
        services.AddScoped<IUnitOfWork>(sp => sp.GetRequiredService<PumpalicaDbContext>());

        services.AddOptions<JwtOptions>()
            .Bind(configuration.GetSection(JwtOptions.SectionName))
            .Validate(o => o.SigningKey.Length >= 32, "Jwt:SigningKey must be at least 32 characters.")
            .ValidateOnStart();
        services.AddSingleton<IPasswordHasher, Pbkdf2PasswordHasher>();
        services.AddSingleton<ISecureTokenGenerator, SecureTokenGenerator>();
        services.AddSingleton<IAccessTokenProvider, JwtAccessTokenProvider>();

        // E-mail, push and video storage are stubs for now; real implementations come next.
        services.AddSingleton<IEmailSender, LoggingEmailSender>();
        services.AddSingleton<INotificationPublisher, LoggingNotificationPublisher>();
        services.AddSingleton<IVideoStorage, FakeVideoStorage>();

        return services;
    }
}
