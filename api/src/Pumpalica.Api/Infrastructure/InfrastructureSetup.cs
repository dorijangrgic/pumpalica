using Azure.Communication.Email;
using Azure.Storage.Blobs;
using Microsoft.EntityFrameworkCore;
using Pumpalica.Api.Application;
using Pumpalica.Api.Application.Email;
using Pumpalica.Api.Application.Notifications;
using Pumpalica.Api.Application.Persistence;
using Pumpalica.Api.Application.Security;
using Pumpalica.Api.Application.Storage;
using Pumpalica.Api.Infrastructure.Email;
using Pumpalica.Api.Infrastructure.Persistence;
using Pumpalica.Api.Infrastructure.Push;
using Pumpalica.Api.Infrastructure.Security;
using Pumpalica.Api.Infrastructure.Storage;

namespace Pumpalica.Api.Infrastructure;

public static class InfrastructureSetup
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

        services.AddVideoStorage(configuration);

        services.AddPush(configuration);

        return services;
    }

    private static void AddVideoStorage(this IServiceCollection services, IConfiguration configuration)
    {
        var section = configuration.GetSection(StorageOptions.SectionName);
        var storage = section.Get<StorageOptions>() ?? new StorageOptions();
        if (!storage.IsConfigured)
        {
            // Local development without Azure: fake links, every video counts as uploaded.
            services.AddSingleton<IVideoStorage, FakeVideoStorage>();
            return;
        }

        services.AddOptions<StorageOptions>()
            .Bind(section)
            .Validate(o => !string.IsNullOrWhiteSpace(o.VideoContainer), "Storage:VideoContainer must be set.")
            .ValidateOnStart();
        var blobService = new BlobServiceClient(storage.ConnectionString);
        services.AddSingleton(blobService);
        services.AddSingleton(blobService.GetBlobContainerClient(storage.VideoContainer));
        services.AddSingleton<IVideoStorage, BlobVideoStorage>();
        services.AddHostedService<BlobStorageInitializer>();
    }

    private static void AddPush(this IServiceCollection services, IConfiguration configuration)
    {
        var section = configuration.GetSection(PushOptions.SectionName);
        var push = section.Get<PushOptions>() ?? new PushOptions();
        if (!push.IsConfigured)
        {
            // Local development without VAPID keys: notifications go to the log.
            services.AddSingleton<LoggingNotificationPublisher>();
            services.AddSingleton<INotificationPublisher>(sp => sp.GetRequiredService<LoggingNotificationPublisher>());
            services.AddSingleton<IPushSender>(sp => sp.GetRequiredService<LoggingNotificationPublisher>());
            return;
        }

        services.AddOptions<PushOptions>()
            .Bind(section)
            // Without its own contact the web app's address is the subject.
            .PostConfigure<Microsoft.Extensions.Options.IOptions<Application.AppOptions>>((o, app) =>
            {
                if (string.IsNullOrWhiteSpace(o.Subject))
                {
                    o.Subject = app.Value.FrontendBaseUrl;
                }
            })
            .Validate(o => o.Subject.StartsWith("mailto:") || o.Subject.StartsWith("https://"),
                "Push:Subject must be a mailto: address or an https URL when VAPID keys are set.")
            .ValidateOnStart();
        services.AddHttpClient(WebPushSender.HttpClientName);
        services.AddSingleton<IPushSender, WebPushSender>();
        services.AddSingleton<PushQueue>();
        services.AddSingleton<INotificationPublisher>(sp => sp.GetRequiredService<PushQueue>());
        services.AddHostedService<PushDeliveryWorker>();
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
