using ECommerce.Application.Abstractions.Services;
using ECommerce.Application.Abstractions.Storage;
using ECommerce.Domain.Entities;
using ECommerce.Persistence.Contexts;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using Npgsql;

namespace ECommerce.Persistence.Services;

/// <summary>Fiziksel ürün görselleri ile TPH kayıtlarını eşleştirir.</summary>
public sealed class ProductImageService(
    ECommerceDbContext dbContext,
    IStorage storage,
    ILogger<ProductImageService> logger) : IProductImageService
{
    public async Task<IReadOnlyList<ProductImageRecord>> ListAsync(
        Guid productId, CancellationToken cancellationToken = default)
    {
        var directory = DirectoryFor(productId);
        var stored = await storage.GetFilesAsync(directory, cancellationToken);
        await EnsureIndexedAsync(productId, directory, stored, cancellationToken);
        var indexed = await dbContext.ProductImages.AsNoTracking()
            .Where(image => image.ProductId == productId && image.Path == directory)
            .ToDictionaryAsync(image => image.FileName, cancellationToken);
        return stored.Where(file => indexed.ContainsKey(file.FileName))
            .Select(file => ToRecord(indexed[file.FileName]))
            .ToArray();
    }

    public async Task<StorageReadResult?> OpenReadAsync(
        Guid productId, string fileName, CancellationToken cancellationToken = default)
    {
        var directory = DirectoryFor(productId);
        var opened = await storage.OpenReadAsync(directory, fileName, cancellationToken);
        if (opened is null) return null;

        try
        {
            await EnsureIndexedAsync(productId, directory, [opened.File], cancellationToken);
            return opened;
        }
        catch
        {
            await opened.Content.DisposeAsync();
            throw;
        }
    }

    public async Task<IReadOnlyList<ProductImageRecord>> UploadAsync(
        Guid productId, IReadOnlyList<UploadFile> uploads,
        CancellationToken cancellationToken = default)
    {
        var directory = DirectoryFor(productId);
        var stored = await storage.UploadAsync(directory, uploads, cancellationToken);
        try
        {
            var records = stored.Select(file => ToEntity(productId, directory, file)).ToArray();
            dbContext.ProductImages.AddRange(records);

            await dbContext.SaveChangesAsync(cancellationToken);
            return records.Select(ToRecord).ToArray();
        }
        catch
        {
            foreach (var file in stored)
            {
                try
                {
                    await storage.DeleteAsync(directory, file.FileName);
                }
                catch (Exception exception) when (exception is IOException or UnauthorizedAccessException)
                {
                    logger.LogWarning(exception,
                        "Veritabanı kaydı başarısız olan ürün görseli {FileName} temizlenemedi.",
                        file.FileName);
                }
            }

            throw;
        }
    }

    private async Task EnsureIndexedAsync(
        Guid productId, string directory, IReadOnlyList<StorageFile> stored,
        CancellationToken cancellationToken)
    {
        if (stored.Count == 0) return;

        var recordedNames = await dbContext.ProductImages.AsNoTracking()
            .Where(image => image.ProductId == productId && image.Path == directory)
            .Select(image => image.FileName)
            .ToListAsync(cancellationToken);
        var recorded = recordedNames.ToHashSet(StringComparer.Ordinal);
        var missing = stored.Where(file => !recorded.Contains(file.FileName))
            .Select(file => ToEntity(productId, directory, file)).ToArray();
        if (missing.Length == 0) return;

        dbContext.ProductImages.AddRange(missing);
        try
        {
            await dbContext.SaveChangesAsync(cancellationToken);
        }
        catch (DbUpdateException exception)
            when (exception.InnerException is PostgresException
                { SqlState: PostgresErrorCodes.UniqueViolation })
        {
            // Eşzamanlı listeleme aynı eski dosyayı önce kaydetmiş olabilir.
            foreach (var image in missing)
                dbContext.Entry(image).State = EntityState.Detached;
        }
    }

    private static ProductImage ToEntity(Guid productId, string directory, StorageFile file) =>
        new()
        {
            Id = Guid.NewGuid(),
            ProductId = productId,
            FileName = file.FileName,
            Path = directory,
            SizeBytes = file.SizeBytes,
            ContentType = file.ContentType
        };

    private static ProductImageRecord ToRecord(ProductImage image) =>
        new(image.Id, image.FileName, image.Path, nameof(ProductImage),
            image.SizeBytes, image.ContentType, image.CreatedDate);

    private static string DirectoryFor(Guid productId) => productId.ToString("N");
}
