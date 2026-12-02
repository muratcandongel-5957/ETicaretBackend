using System.Globalization;
using System.Text;
using System.Text.RegularExpressions;
using ECommerce.Application.Abstractions.Services;

namespace ECommerce.Infrastructure.Storage;

/// <summary>Yerel ve bulut sağlayıcılarının ortak görsel kuralları.</summary>
internal static class StorageFileRules
{
    public const int MaxFiles = 5;
    public const long MaxFileBytes = 5 * 1024 * 1024;

    public static void ValidateDirectory(string directory)
    {
        if (string.IsNullOrWhiteSpace(directory) || Path.IsPathRooted(directory) ||
            directory.Split(['/', '\\']).Any(segment =>
                !Regex.IsMatch(segment, "^[a-zA-Z0-9_-]+$", RegexOptions.CultureInvariant)))
            throw new ArgumentException("Geçersiz dosya dizini.", nameof(directory));
    }

    public static bool IsStoredFileName(string fileName) =>
        !string.IsNullOrEmpty(fileName) && fileName.Length <= 90 && Regex.IsMatch(fileName,
            "^[a-z0-9]+(?:-[a-z0-9]+)*\\.(jpg|png|webp)$",
            RegexOptions.CultureInvariant);

    public static string ContentTypeFor(string fileName) => Path.GetExtension(fileName) switch
    {
        ".jpg" => "image/jpeg",
        ".png" => "image/png",
        ".webp" => "image/webp",
        _ => throw new InvalidOperationException("Desteklenmeyen kayıtlı dosya türü.")
    };

    public static async Task<IReadOnlyList<PreparedUpload>> PrepareUploadsAsync(
        IReadOnlyList<UploadFile> files, CancellationToken cancellationToken)
    {
        if (files.Count is < 1 or > MaxFiles)
            throw new ArgumentException($"Bir istekte 1 ile {MaxFiles} görsel yükleyin.");

        var result = new List<PreparedUpload>(files.Count);
        foreach (var file in files)
        {
            if (file.Length is < 1 or > MaxFileBytes)
                throw new ArgumentException("Her görsel 1 bayt ile 5 MB arasında olmalıdır.");

            var extension = Path.GetExtension(file.FileName).ToLowerInvariant();
            if (extension is not (".jpg" or ".jpeg" or ".png" or ".webp") ||
                !await HasValidSignatureAsync(file, extension, cancellationToken))
                throw new ArgumentException("Yalnızca geçerli JPEG, PNG veya WebP görselleri yüklenebilir.");

            var normalizedExtension = extension == ".jpeg" ? ".jpg" : extension;
            result.Add(new PreparedUpload(CreateSlug(file.FileName), normalizedExtension,
                ContentTypeFor($"image{normalizedExtension}")));
        }

        return result;
    }

    private static string CreateSlug(string fileName)
    {
        var name = Path.GetFileNameWithoutExtension(fileName.Replace('\\', '/'));
        var normalized = name.Replace('İ', 'I').Replace('ı', 'i')
            .Normalize(NormalizationForm.FormD).ToLowerInvariant();
        var slug = new StringBuilder(80);

        foreach (var character in normalized)
        {
            if (CharUnicodeInfo.GetUnicodeCategory(character) == UnicodeCategory.NonSpacingMark)
                continue;

            if (character is >= 'a' and <= 'z' or >= '0' and <= '9')
                slug.Append(character);
            else if (slug.Length > 0 && slug[^1] != '-')
                slug.Append('-');

            if (slug.Length >= 80) break;
        }

        var result = slug.ToString().TrimEnd('-');
        if (result.Length == 0 || Regex.IsMatch(result,
                "^(con|prn|aux|nul|com[1-9]|lpt[1-9])$", RegexOptions.CultureInvariant))
            return "gorsel";

        return result;
    }

    private static async Task<bool> HasValidSignatureAsync(
        UploadFile file, string extension, CancellationToken cancellationToken)
    {
        var requiredBytes = extension switch
        {
            ".jpg" or ".jpeg" => 3,
            ".png" => 8,
            ".webp" => 12,
            _ => 12
        };
        if (file.Length < requiredBytes) return false;

        var header = new byte[requiredBytes];
        await using var stream = file.OpenReadStream();
        try
        {
            await stream.ReadExactlyAsync(header, cancellationToken);
        }
        catch (EndOfStreamException)
        {
            return false;
        }

        return extension switch
        {
            ".jpg" or ".jpeg" => header[0] == 0xff && header[1] == 0xd8 && header[2] == 0xff,
            ".png" => header.AsSpan().SequenceEqual(
                new byte[] { 0x89, 0x50, 0x4e, 0x47, 0x0d, 0x0a, 0x1a, 0x0a }),
            ".webp" => header.AsSpan(0, 4).SequenceEqual("RIFF"u8) &&
                header.AsSpan(8, 4).SequenceEqual("WEBP"u8),
            _ => false
        };
    }
}

internal sealed record PreparedUpload(string Slug, string Extension, string ContentType);
