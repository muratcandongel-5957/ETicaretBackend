using ECommerce.Domain.Entities.Common;

namespace ECommerce.Domain.Entities;

/// <summary>TPH dosya hiyerarşisinin ortak alanları.</summary>
public abstract class FileRecord : BaseEntity
{
    public string FileName { get; set; } = string.Empty;

    /// <summary>Dosya deposunun köküne göre göreli dizin.</summary>
    public string Path { get; set; } = string.Empty;

    public long SizeBytes { get; set; }

    public string ContentType { get; set; } = string.Empty;
}

public sealed class ProductImage : FileRecord
{
    public Guid ProductId { get; set; }

    public Product Product { get; set; } = null!;
}

public sealed class PdfFile : FileRecord;

public sealed class Mp4File : FileRecord;
