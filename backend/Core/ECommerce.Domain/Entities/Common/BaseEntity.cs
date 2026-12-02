namespace ECommerce.Domain.Entities.Common;

/// <summary>
/// Tüm domain varlıklarına ortak kimlik ve oluşturulma zamanını verir.
/// Domain katmanı veritabanı veya HTTP ayrıntılarını bilmez.
/// </summary>
public abstract class BaseEntity
{
    /// <summary>Örnek ürünlerdeki Guid kimlikleriyle tutarlı ortak anahtar.</summary>
    public Guid Id { get; set; }

    /// <summary>Varlığın UTC oluşturulma zamanı.</summary>
    public DateTime CreatedDate { get; set; }

    /// <summary>Varlık ilk kez değiştirildiğinde UTC olarak doldurulur.</summary>
    public DateTime? UpdatedDate { get; set; }
}
