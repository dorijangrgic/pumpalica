namespace Pumpalica.Api.Application.Storage;

public interface IVideoStorage
{
    SignedUrl CreateUploadUrl(Guid videoId);

    SignedUrl CreateReadUrl(Guid videoId);

    Task<bool> ExistsAsync(Guid videoId, CancellationToken cancellationToken = default);

    Task DeleteAsync(Guid videoId, CancellationToken cancellationToken = default);
}
