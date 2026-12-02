namespace ECommerce.Application.Abstractions.Services;

/// <summary>Fiziksel dosya işlemleri için HTTP türlerinden bağımsız sözleşme.</summary>
public interface IFileService
{
    IReadOnlyList<StoredFile> List(string directory);

    Task<IReadOnlyList<StoredFile>> UploadAsync(
        string directory, IReadOnlyList<UploadFile> files, CancellationToken cancellationToken = default);

    StoredFile? Find(string directory, string fileName);

    void Delete(string directory, string fileName);

    void DeleteAll(string directory);
}

/// <summary>İçerik akışı gerektiğinde yeniden açılabilir olmalıdır.</summary>
public sealed record UploadFile(string FileName, long Length, Func<Stream> OpenReadStream);

public sealed record StoredFile(
    string FileName, long SizeBytes, string ContentType, string PhysicalPath);
