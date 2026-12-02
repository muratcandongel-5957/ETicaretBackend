namespace ECommerce.Domain.Entities;

public sealed class OrderLine
{
    public Guid OrderId { get; set; }
    public Guid ProductId { get; set; }
    public string ProductName { get; set; } = "";
    public int Quantity { get; set; }
    public long UnitPrice { get; set; }
}
