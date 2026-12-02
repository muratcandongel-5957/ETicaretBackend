using Azure;
using Azure.Storage.Blobs;
using Azure.Storage.Blobs.Models;
using ECommerce.Application.Abstractions.Services;
using ECommerce.Application.Abstractions.Storage;
using Microsoft.Extensions.Logging;

namespace ECommerce.Infrastructure.Storage;

/// <summary>Ürün görsellerini özel bir Azure Blob container'ında saklar.</summary>
public sealed class AzureBlobStorage(
    BlobContainerClient container,
    ILogger<AzureBlobStorage> logger) : IStorage
{
    public string Name => "Azure";

    public async Task<IReadOnlyList<StorageFile>> GetFilesAsync(
        string directory, CancellationToken cancellationToken = default)
    {
        var prefix = PrefixFor(directory);
        var results = new List<(StorageFile File, DateTimeOffset? Modified)>();
        try
        {
            await foreach (var blob in container.GetBlobsAsync(
                new GetBlobsOptions { Prefix = prefix }, cancellationToken))
            {
                var fileName = blob.Name[prefix.Length..];
                if (!StorageFileRules.IsStoredFileName(fileName)) continue;

                results.Add((new StorageFile(fileName,
                    blob.Properties.ContentLength ?? 0,
                    StorageFileRules.ContentTypeFor(fileName)),
                    blob.Properties.LastModified));
            }
        }
        catch (RequestFailedException exception) when (exception.Status == 404)
        {
            return [];
        }

        return results.OrderByDescending(item => item.Modified)
            .ThenBy(item => item.File.FileName, StringComparer.Ordinal)
            .Select(item => item.File).ToArray();
    }

    public async Task<bool> HasFileAsync(
        string directory, string fileName, CancellationToken cancellationToken = default)
    {
        var blobName = BlobNameFor(directory, fileName);
        try
        {
            return (await container.GetBlobClient(blobName)
                .ExistsAsync(cancellationToken)).Value;
        }
        catch (RequestFailedException exception) when (exception.Status == 404)
        {
            return false;
        }
    }

    public async Task<IReadOnlyList<StorageFile>> UploadAsync(
        string directory, IReadOnlyList<UploadFile> files,
        CancellationToken cancellationToken = default)
    {
        var prefix = PrefixFor(directory);
        var prepared = await StorageFileRules.PrepareUploadsAsync(files, cancellationToken);
        await container.CreateIfNotExistsAsync(cancellationToken: cancellationToken);

        var uploaded = new List<StorageFile>(files.Count);
        try
        {
            for (var index = 0; index < files.Count; index++)
            {
                var saved = false;
                for (var sequence = 1; sequence <= 1000; sequence++)
                {
                    var suffix = sequence == 1 ? "" : $"-{sequence}";
                    var fileName = $"{prepared[index].Slug}{suffix}{prepared[index].Extension}";
                    var blob = container.GetBlobClient(prefix + fileName);
                    var options = new BlobUploadOptions
                    {
                        HttpHeaders = new BlobHttpHeaders
                        {
                            ContentType = prepared[index].ContentType
                        },
                        Conditions = new BlobRequestConditions { IfNoneMatch = ETag.All }
                    };

                    try
                    {
                        await using var stream = files[index].OpenReadStream();
                        await blob.UploadAsync(stream, options, cancellationToken);
                        uploaded.Add(new StorageFile(fileName, files[index].Length,
                            prepared[index].ContentType));
                        saved = true;
                        break;
                    }
                    catch (RequestFailedException exception) when (
                        exception.Status == 412 || exception.ErrorCode == "BlobAlreadyExists")
                    {
                        // Eşzamanlı yükleme aynı adı aldı; sonraki sıra numarasını dene.
                    }
                }

                if (!saved)
                    throw new IOException("Dosya için benzersiz bir ad oluşturulamadı.");
            }

            return uploaded;
        }
        catch
        {
            foreach (var file in uploaded)
            {
                try
                {
                    await DeleteAsync(directory, file.FileName);
                }
                catch (Exception exception)
                {
                    logger.LogWarning(exception,
                        "Başarısız yüklemeden sonra Azure Blob {FileName} temizlenemedi.",
                        file.FileName);
                }
            }

            throw;
        }
    }

    public async Task<StorageReadResult?> OpenReadAsync(
        string directory, string fileName, CancellationToken cancellationToken = default)
    {
        var blob = container.GetBlobClient(BlobNameFor(directory, fileName));
        try
        {
            var properties = await blob.GetPropertiesAsync(cancellationToken: cancellationToken);
            var download = await blob.DownloadStreamingAsync(cancellationToken: cancellationToken);
            return new StorageReadResult(
                new StorageFile(fileName, properties.Value.ContentLength,
                    StorageFileRules.ContentTypeFor(fileName)),
                download.Value.Content);
        }
        catch (RequestFailedException exception) when (exception.Status == 404)
        {
            return null;
        }
    }

    public async Task DeleteAsync(
        string directory, string fileName, CancellationToken cancellationToken = default)
    {
        var blobName = BlobNameFor(directory, fileName);
        try
        {
            await container.DeleteBlobIfExistsAsync(blobName,
                cancellationToken: cancellationToken);
        }
        catch (RequestFailedException exception) when (exception.Status == 404)
        {
            // Container henüz oluşturulmamış olabilir.
        }
    }

    public async Task DeleteAllAsync(
        string directory, CancellationToken cancellationToken = default)
    {
        var prefix = PrefixFor(directory);
        try
        {
            await foreach (var blob in container.GetBlobsAsync(
                new GetBlobsOptions { Prefix = prefix }, cancellationToken))
            {
                await container.DeleteBlobIfExistsAsync(blob.Name,
                    cancellationToken: cancellationToken);
            }
        }
        catch (RequestFailedException exception) when (exception.Status == 404)
        {
            // Container henüz oluşturulmamış olabilir.
        }
    }

    private static string PrefixFor(string directory)
    {
        StorageFileRules.ValidateDirectory(directory);
        return directory.Replace('\\', '/') + "/";
    }

    private static string BlobNameFor(string directory, string fileName)
    {
        var prefix = PrefixFor(directory);
        if (!StorageFileRules.IsStoredFileName(fileName))
            throw new ArgumentException("Geçersiz dosya adı.", nameof(fileName));

        return prefix + fileName;
    }
}
