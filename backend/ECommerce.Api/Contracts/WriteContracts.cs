namespace ECommerce.Api.Contracts;

/// <summary>Ürün oluşturma ve güncelleme alanları.</summary>
public sealed class ProductRequest
{
    public string Name { get; set; } = string.Empty;

    public int Stock { get; set; }

    public long Price { get; set; }
}

/// <summary>Müşteri oluşturma ve güncelleme alanları.</summary>
public sealed class CustomerRequest
{
    public string Name { get; set; } = string.Empty;
}

/// <summary>Sipariş ve ürün ilişkilerini oluşturma ve güncelleme alanları.</summary>
public sealed class OrderRequest
{
    public Guid CustomerId { get; set; }

    public string Description { get; set; } = string.Empty;

    public string Address { get; set; } = string.Empty;

    public List<Guid> ProductIds { get; set; } = [];
}

public sealed record CustomerResponse(Guid Id, string Name, DateTime CreatedDate, DateTime? UpdatedDate);

public sealed record OrderResponse(
    Guid Id, Guid CustomerId, string Description, string Address, Guid[] ProductIds,
    DateTime CreatedDate, DateTime? UpdatedDate, Guid? BasketId,
    OrderLineResponse[] Lines, decimal? Total, DateTime? CompletedAt, string? CustomerName,
    string[] ProductNames);

public sealed record OrderLineResponse(Guid ProductId, string ProductName, int Quantity, long UnitPrice);
