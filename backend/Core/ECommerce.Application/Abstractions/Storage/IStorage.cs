using ECommerce.Application.Abstractions.Services;

namespace ECommerce.Application.Abstractions.Storage;

/// <summary>Dosya deposunu fiziksel yol veya sağlayıcı ayrıntısına bağlamayan sözleşme.</summary>
public interface IStorage
{
    string Name { get; }

    Task<IReadOnlyList<StorageFile>> GetFilesAsync(
        string directory, CancellationToken cancellationToken = default);

    Task<bool> HasFileAsync(
        string directory, string fileName, CancellationToken cancellationToken = default);

    Task<IReadOnlyList<StorageFile>> UploadAsync(
        string directory, IReadOnlyList<UploadFile> files,
        CancellationToken cancellationToken = default);

    Task<StorageReadResult?> OpenReadAsync(
        string directory, string fileName, CancellationToken cancellationToken = default);

    Task DeleteAsync(
        string directory, string fileName, CancellationToken cancellationToken = default);

    Task DeleteAllAsync(string directory, CancellationToken cancellationToken = default);
}

public sealed record StorageFile(string FileName, long SizeBytes, string ContentType);

/// <summary>İçerik akışını tüketen taraf kullanım sonunda kapatır.</summary>
public sealed record StorageReadResult(StorageFile File, Stream Content);
