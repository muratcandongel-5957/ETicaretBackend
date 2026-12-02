using ECommerce.Domain.Entities.Common;

namespace ECommerce.Domain.Entities;

/// <summary>
/// Tek bir müşteriye ait sipariş. Ürünlerle çoktan çoğa ilişki kurar.
/// </summary>
public sealed class Order : BaseEntity
{
    public Guid CustomerId { get; set; }

    public Customer Customer { get; set; } = null!;

    public string Description { get; set; } = string.Empty;

    public string Address { get; set; } = string.Empty;

    public ICollection<Product> Products { get; set; } = new List<Product>();
}
