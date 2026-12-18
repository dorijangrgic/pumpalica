using Pumpalica.Api.Application.Storage;


namespace Pumpalica.Api.Infrastructure.Storage;

/// <summary>
/// Development stand-in for Azure Blob Storage: hands out fake URLs and treats every video as uploaded,
/// so the submission flow can be tried before Blob + SAS is wired up.
/// </summary>
internal sealed class FakeVideoStorage(TimeProvider timeProvider) : IVideoStorage
{
    private static readonly TimeSpan UrlLifetime = TimeSpan.FromMinutes(15);

    public SignedUrl CreateUploadUrl(Guid videoId) => CreateUrl(videoId, "upload");

    public SignedUrl CreateReadUrl(Guid videoId) => CreateUrl(videoId, "read");

    public Task<bool> ExistsAsync(Guid videoId, CancellationToken cancellationToken = default) => Task.FromResult(true);

    public Task DeleteAsync(Guid videoId, CancellationToken cancellationToken = default) => Task.CompletedTask;

    private SignedUrl CreateUrl(Guid videoId, string mode) =>
        new(new Uri($"https://fake-storage.local/videos/{videoId}?mode={mode}"),
            timeProvider.GetUtcNow().UtcDateTime.Add(UrlLifetime));
}
