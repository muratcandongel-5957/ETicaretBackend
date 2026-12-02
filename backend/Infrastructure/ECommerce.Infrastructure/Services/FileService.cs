using ECommerce.Application.Abstractions.Services;
using ECommerce.Infrastructure.Storage;
using Microsoft.Extensions.Configuration;

namespace ECommerce.Infrastructure.Services;

/// <summary>Dosyaları uygulama ağacı dışında, yapılandırılabilir bir kökte saklar.</summary>
public sealed class FileService(IConfiguration configuration) : IFileService
{
    public const int MaxFiles = StorageFileRules.MaxFiles;
    public const long MaxFileBytes = StorageFileRules.MaxFileBytes;

    private readonly string root = Path.GetFullPath(
        configuration["FileStorage:RootPath"] ??
        configuration["ProductImages:StoragePath"] ??
        Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
            "ECommerce", "product-images"));

    public IReadOnlyList<StoredFile> List(string directory)
    {
        var path = ResolveDirectory(directory);
        if (!Directory.Exists(path)) return [];

        return Directory.EnumerateFiles(path)
            .Select(file => new FileInfo(file))
            .Where(file => StorageFileRules.IsStoredFileName(file.Name))
            .OrderByDescending(file => file.LastWriteTimeUtc)
            .ThenBy(file => file.Name)
            .Select(file => ToStoredFile(file.FullName))
            .ToArray();
    }

    public async Task<IReadOnlyList<StoredFile>> UploadAsync(
        string directory, IReadOnlyList<UploadFile> files, CancellationToken cancellationToken = default)
    {
        var path = ResolveDirectory(directory);
        var prepared = await StorageFileRules.PrepareUploadsAsync(files, cancellationToken);

        Directory.CreateDirectory(path);
        var savedPaths = new List<string>(files.Count);
        try
        {
            for (var index = 0; index < files.Count; index++)
            {
                var saved = false;
                for (var sequence = 1; sequence <= 1000; sequence++)
                {
                    var suffix = sequence == 1 ? "" : $"-{sequence}";
                    var fileName = $"{prepared[index].Slug}{suffix}{prepared[index].Extension}";
                    var fullPath = Path.Combine(path, fileName);
                    try
                    {
                        await CopyFileAsync(fullPath, files[index], cancellationToken);
                        savedPaths.Add(fullPath);
                        saved = true;
                        break;
                    }
                    catch (IOException) when (File.Exists(fullPath))
                    {
                        // CreateNew aynı adı başka bir istek kullandığında sonraki adı dener.
                    }
                }

                if (!saved)
                    throw new IOException("Dosya için benzersiz bir ad oluşturulamadı.");
            }

            return savedPaths.Select(ToStoredFile).ToArray();
        }
        catch
        {
            foreach (var savedPath in savedPaths)
                File.Delete(savedPath);
            throw;
        }
    }

    public StoredFile? Find(string directory, string fileName)
    {
        var path = ResolveDirectory(directory);
        if (!StorageFileRules.IsStoredFileName(fileName)) return null;

        var fullPath = Path.Combine(path, fileName);
        return File.Exists(fullPath) ? ToStoredFile(fullPath) : null;
    }

    public void DeleteAll(string directory)
    {
        var path = ResolveDirectory(directory);
        if (Directory.Exists(path)) Directory.Delete(path, recursive: true);
    }

    public void Delete(string directory, string fileName)
    {
        var path = ResolveDirectory(directory);
        if (!StorageFileRules.IsStoredFileName(fileName))
            throw new ArgumentException("Geçersiz dosya adı.", nameof(fileName));

        File.Delete(Path.Combine(path, fileName));
    }

    private string ResolveDirectory(string directory)
    {
        StorageFileRules.ValidateDirectory(directory);

        return Path.Combine(root, directory.Replace('/', Path.DirectorySeparatorChar)
            .Replace('\\', Path.DirectorySeparatorChar));
    }

    private static async Task CopyFileAsync(
        string path, UploadFile file, CancellationToken cancellationToken)
    {
        var created = false;
        try
        {
            await using (var destination = new FileStream(path, FileMode.CreateNew,
                FileAccess.Write, FileShare.None, 81920, useAsync: true))
            {
                created = true;
                await using var source = file.OpenReadStream();
                await source.CopyToAsync(destination, cancellationToken);
            }
        }
        catch
        {
            if (created) File.Delete(path);
            throw;
        }
    }

    private static StoredFile ToStoredFile(string path)
    {
        var info = new FileInfo(path);
        var contentType = StorageFileRules.ContentTypeFor(info.Name);
        return new StoredFile(info.Name, info.Length, contentType, info.FullName);
    }
}
