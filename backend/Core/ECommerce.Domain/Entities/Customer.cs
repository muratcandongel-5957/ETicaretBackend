using ECommerce.Domain.Entities.Common;

namespace ECommerce.Domain.Entities;

/// <summary>
/// Siparişleri veren müşteriyi temsil eder. Bir müşterinin birden fazla siparişi olabilir.
/// </summary>
public sealed class Customer : BaseEntity
{
    public Guid? UserId { get; set; }
    public string Name { get; set; } = string.Empty;

    public ICollection<Order> Orders { get; set; } = new List<Order>();
}
