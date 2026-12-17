using Azure;
using Azure.Storage.Blobs;
using Azure.Storage.Sas;
using Microsoft.Extensions.Options;
using Pumpalica.Api.Common.Abstractions;

namespace Pumpalica.Api.Infrastructure.Storage;

/// <summary>
/// Videos live in Azure Blob Storage, one blob per video named by its GUID. The browser uploads and plays them
/// directly with short-lived SAS links, so video bytes never pass through the API.
/// </summary>
internal sealed class BlobVideoStorage(
    BlobContainerClient container,
    IOptions<StorageOptions> options,
    TimeProvider timeProvider) : IVideoStorage
{
    private readonly StorageOptions _options = options.Value;

    public SignedUrl CreateUploadUrl(Guid videoId) =>
        CreateUrl(videoId, BlobSasPermissions.Create | BlobSasPermissions.Write, _options.UploadUrlLifetimeMinutes);

    public SignedUrl CreateReadUrl(Guid videoId) =>
        CreateUrl(videoId, BlobSasPermissions.Read, _options.ReadUrlLifetimeMinutes);

    /// <summary>An empty blob does not count: a broken upload (e.g. 0 bytes from iOS) must not be confirmed.</summary>
    public async Task<bool> ExistsAsync(Guid videoId, CancellationToken cancellationToken = default)
    {
        try
        {
            var properties = await Blob(videoId).GetPropertiesAsync(cancellationToken: cancellationToken);
            return properties.Value.ContentLength > 0;
        }
        catch (RequestFailedException ex) when (ex.Status == 404)
        {
            return false;
        }
    }

    public async Task DeleteAsync(Guid videoId, CancellationToken cancellationToken = default) =>
        await Blob(videoId).DeleteIfExistsAsync(cancellationToken: cancellationToken);

    private BlobClient Blob(Guid videoId) => container.GetBlobClient(videoId.ToString());

    private SignedUrl CreateUrl(Guid videoId, BlobSasPermissions permissions, int lifetimeMinutes)
    {
        var now = timeProvider.GetUtcNow();
        var expiresAt = now.AddMinutes(lifetimeMinutes);
        var sas = new BlobSasBuilder(permissions, expiresAt)
        {
            BlobContainerName = container.Name,
            BlobName = videoId.ToString(),
            Resource = "b",
            // Small allowance for clock differences between the server and Azure.
            StartsOn = now.AddMinutes(-5),
            Protocol = SasProtocol.Https
        };
        return new SignedUrl(Blob(videoId).GenerateSasUri(sas), expiresAt.UtcDateTime);
    }
}
