using ECommerce.Domain.Entities;

namespace ECommerce.Application.Abstractions.Services;

public sealed record BasketItemView(Guid Id, Guid ProductId, string ProductName, long UnitPrice,
    int Quantity, int Stock)
{
    public decimal Subtotal => (decimal)UnitPrice * Quantity;
}

public sealed record BasketView(Guid? Id, IReadOnlyList<BasketItemView> Items)
{
    public decimal Total => Items.Sum(item => item.Subtotal);
}

public sealed record CheckoutReceipt(Guid OrderId, decimal Total);
public sealed record CheckoutResult(CheckoutReceipt Receipt, bool Created, IReadOnlyList<Product> Products);

public enum BasketError { NotFound, Conflict }

public sealed class BasketException(BasketError error, string message) : Exception(message)
{
    public BasketError Error { get; } = error;
}

public interface IBasketService
{
    Task<BasketView> GetAsync(Guid userId, CancellationToken ct);
    Task<BasketView> AddAsync(Guid userId, Guid productId, int quantity, CancellationToken ct);
    Task<BasketView> UpdateItemAsync(Guid userId, Guid itemId, int quantity, CancellationToken ct);
    Task<BasketView> RemoveItemAsync(Guid userId, Guid itemId, CancellationToken ct);
    Task<CheckoutResult> CheckoutAsync(Guid userId, string customerName, Guid basketId, string address,
        string? note, decimal expectedTotal, CancellationToken ct);
}

public interface IShoppingChangePublisher
{
    Task BasketChangedAsync(Guid userId);
    Task OrderChangedAsync(Guid orderId);
}
