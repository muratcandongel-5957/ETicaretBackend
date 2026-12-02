using ECommerce.Application.Abstractions.Storage;

namespace ECommerce.Application.Abstractions.Services;

/// <summary>Ürün görsellerinin fiziksel dosyasını ve TPH kaydını birlikte yönetir.</summary>
public interface IProductImageService
{
    Task<IReadOnlyList<ProductImageRecord>> ListAsync(Guid productId, CancellationToken cancellationToken = default);

    Task<IReadOnlyList<ProductImageRecord>> UploadAsync(
        Guid productId, IReadOnlyList<UploadFile> uploads, CancellationToken cancellationToken = default);

    Task<StorageReadResult?> OpenReadAsync(
        Guid productId, string fileName, CancellationToken cancellationToken = default);
}

public sealed record ProductImageRecord(
    Guid Id, string FileName, string Path, string FileType,
    long SizeBytes, string ContentType, DateTime CreatedDate);
