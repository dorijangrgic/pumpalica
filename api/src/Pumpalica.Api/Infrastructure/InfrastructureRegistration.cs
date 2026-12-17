using Azure.Communication.Email;
using Microsoft.EntityFrameworkCore;
using Pumpalica.Api.Common.Abstractions;
using Pumpalica.Api.Infrastructure.Email;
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

        services.AddEmail(configuration);

        // Push and video storage are stubs for now; real implementations come next.
        services.AddSingleton<INotificationPublisher, LoggingNotificationPublisher>();
        services.AddSingleton<IVideoStorage, FakeVideoStorage>();

        return services;
    }

    private static void AddEmail(this IServiceCollection services, IConfiguration configuration)
    {
        var section = configuration.GetSection(EmailOptions.SectionName);
        var email = section.Get<EmailOptions>() ?? new EmailOptions();
        if (!email.IsConfigured)
        {
            // Local development: no Azure resource needed, e-mails (with their links) go to the log.
            services.AddSingleton<IEmailSender, LoggingEmailSender>();
            return;
        }

        services.AddOptions<EmailOptions>()
            .Bind(section)
            .Validate(o => o.SenderAddress.Contains('@'), "Email:SenderAddress must be set when Email:ConnectionString is set.")
            .ValidateOnStart();
        services.AddSingleton(new EmailClient(email.ConnectionString));
        services.AddSingleton<IEmailSender, AzureEmailSender>();
    }
}
