using ECommerce.Domain.Entities;

namespace ECommerce.Application.Abstractions.Services;

/// <summary>Ürün, müşteri ve sipariş yazma işlemlerini sunar.</summary>
public interface ICommerceWriteService
{
    Task<Product?> UpdateProductAsync(Guid id, Product changes, CancellationToken cancellationToken = default);
    Task<Customer> CreateCustomerAsync(Customer customer, CancellationToken cancellationToken = default);
    Task<Customer?> UpdateCustomerAsync(Guid id, Customer changes, CancellationToken cancellationToken = default);
    Task<Order> CreateOrderAsync(Order order, IReadOnlyCollection<Guid> productIds,
        CancellationToken cancellationToken = default);
    Task<Order?> UpdateOrderAsync(Guid id, Order changes, IReadOnlyCollection<Guid> productIds,
        CancellationToken cancellationToken = default);
}
