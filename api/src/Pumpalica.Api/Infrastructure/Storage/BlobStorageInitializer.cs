using Azure.Storage.Blobs;
using Azure.Storage.Blobs.Models;
using Microsoft.Extensions.Options;
using Pumpalica.Api.Common;

namespace Pumpalica.Api.Infrastructure.Storage;

/// <summary>
/// On start: creates the private video container if missing and makes sure the storage account allows the PWA's
/// origins (CORS) to PUT and GET blobs, so no manual portal setup is needed. Failures are logged, not fatal.
/// </summary>
internal sealed class BlobStorageInitializer(
    BlobServiceClient service,
    IOptions<StorageOptions> storageOptions,
    IConfiguration configuration,
    ILogger<BlobStorageInitializer> logger) : IHostedService
{
    private const string Methods = "GET,HEAD,PUT,OPTIONS";

    public async Task StartAsync(CancellationToken cancellationToken)
    {
        try
        {
            var container = service.GetBlobContainerClient(storageOptions.Value.VideoContainer);
            await container.CreateIfNotExistsAsync(PublicAccessType.None, cancellationToken: cancellationToken);
            await EnsureCorsAsync(cancellationToken);
            logger.LogInformation("Blob storage ready: container {Container}", container.Name);
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Blob storage setup failed; video upload may not work");
        }
    }

    public Task StopAsync(CancellationToken cancellationToken) => Task.CompletedTask;

    private async Task EnsureCorsAsync(CancellationToken cancellationToken)
    {
        var origins = CorsOrigins.From(configuration);
        if (origins.Length == 0)
        {
            return;
        }

        var properties = (await service.GetPropertiesAsync(cancellationToken)).Value;
        var originList = string.Join(',', origins);
        if (properties.Cors.Any(rule => rule.AllowedOrigins == originList && rule.AllowedMethods == Methods))
        {
            return;
        }

        // Keep rules someone added by hand; only our own (same origins) is replaced.
        var rules = properties.Cors.Where(rule => rule.AllowedOrigins != originList).ToList();
        rules.Add(new BlobCorsRule
        {
            AllowedOrigins = originList,
            AllowedMethods = Methods,
            AllowedHeaders = "*",
            ExposedHeaders = "*",
            MaxAgeInSeconds = 3600
        });

        await service.SetPropertiesAsync(new BlobServiceProperties { Cors = rules }, cancellationToken);
        logger.LogInformation("Blob CORS set for {Origins}", originList);
    }
}
