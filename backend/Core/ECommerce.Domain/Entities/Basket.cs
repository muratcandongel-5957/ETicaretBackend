using ECommerce.Domain.Entities.Common;

namespace ECommerce.Domain.Entities;

public sealed class Basket : BaseEntity
{
    public Guid UserId { get; set; }
    public DateTime? CheckedOutAt { get; set; }
    public ICollection<BasketItem> Items { get; set; } = new List<BasketItem>();
}

public sealed class BasketItem : BaseEntity
{
    public Guid BasketId { get; set; }
    public Guid ProductId { get; set; }
    public Product Product { get; set; } = null!;
    public int Quantity { get; set; }
}
