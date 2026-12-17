namespace Pumpalica.Application.Abstractions;

public interface IVideoStorage
{
    SignedUrl CreateUploadUrl(Guid videoId);

    SignedUrl CreateReadUrl(Guid videoId);

    Task<bool> ExistsAsync(Guid videoId, CancellationToken cancellationToken = default);

    Task DeleteAsync(Guid videoId, CancellationToken cancellationToken = default);
}

public sealed record SignedUrl(Uri Url, DateTime ExpiresAt);
