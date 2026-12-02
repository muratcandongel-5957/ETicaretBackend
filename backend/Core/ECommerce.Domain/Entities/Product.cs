using ECommerce.Domain.Entities.Common;

namespace ECommerce.Domain.Entities;

/// <summary>
/// Ürünün iş alanındaki yalın modeli; saklama ve sunum teknolojilerinden bağımsızdır.
/// </summary>
public sealed class Product : BaseEntity
{
    public string Name { get; set; } = string.Empty;

    public int Stock { get; set; }

    /// <summary>Örnek modeldeki gibi tam sayı fiyat değeri.</summary>
    public long Price { get; set; }

    /// <summary>Bir ürünün yer aldığı siparişler; ara tablo Persistence katmanında eşlenir.</summary>
    public ICollection<Order> Orders { get; set; } = new List<Order>();

    public ICollection<ProductImage> Images { get; set; } = new List<ProductImage>();
}
