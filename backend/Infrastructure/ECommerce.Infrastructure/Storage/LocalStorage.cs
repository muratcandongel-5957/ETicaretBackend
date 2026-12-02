using ECommerce.Application.Abstractions.Services;
using ECommerce.Application.Abstractions.Storage;

namespace ECommerce.Infrastructure.Storage;

/// <summary>Mevcut fiziksel dosya servisini sağlayıcı bağımsız storage sözleşmesine uyarlar.</summary>
public sealed class LocalStorage(IFileService files) : IStorage
{
    public string Name => "Local";

    public Task<IReadOnlyList<StorageFile>> GetFilesAsync(
        string directory, CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();
        return Task.FromResult<IReadOnlyList<StorageFile>>(
            files.List(directory).Select(ToStorageFile).ToArray());
    }

    public Task<bool> HasFileAsync(
        string directory, string fileName, CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();
        return Task.FromResult(files.Find(directory, fileName) is not null);
    }

    public async Task<IReadOnlyList<StorageFile>> UploadAsync(
        string directory, IReadOnlyList<UploadFile> uploads,
        CancellationToken cancellationToken = default) =>
        (await files.UploadAsync(directory, uploads, cancellationToken))
            .Select(ToStorageFile).ToArray();

    public Task<StorageReadResult?> OpenReadAsync(
        string directory, string fileName, CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();
        var file = files.Find(directory, fileName);
        if (file is null)
            return Task.FromResult<StorageReadResult?>(null);

        try
        {
            var stream = new FileStream(file.PhysicalPath, FileMode.Open,
                FileAccess.Read, FileShare.Read, 81920, useAsync: true);
            return Task.FromResult<StorageReadResult?>(
                new StorageReadResult(ToStorageFile(file), stream));
        }
        catch (Exception exception) when (exception is FileNotFoundException or DirectoryNotFoundException)
        {
            return Task.FromResult<StorageReadResult?>(null);
        }
    }

    public Task DeleteAsync(
        string directory, string fileName, CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();
        files.Delete(directory, fileName);
        return Task.CompletedTask;
    }

    public Task DeleteAllAsync(string directory, CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();
        files.DeleteAll(directory);
        return Task.CompletedTask;
    }

    private static StorageFile ToStorageFile(StoredFile file) =>
        new(file.FileName, file.SizeBytes, file.ContentType);
}
