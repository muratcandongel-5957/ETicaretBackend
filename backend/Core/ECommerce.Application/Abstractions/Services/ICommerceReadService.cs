using ECommerce.Domain.Entities;

namespace ECommerce.Application.Abstractions.Services;

/// <summary>Müşteri ve sipariş okuma senaryolarını sunar.</summary>
public interface ICommerceReadService
{
    Task<IReadOnlyList<Customer>> GetCustomersAsync(CancellationToken cancellationToken = default);
    Task<Customer?> GetCustomerAsync(Guid id, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<Order>> GetOrdersAsync(CancellationToken cancellationToken = default);
    Task<Order?> GetOrderAsync(Guid id, CancellationToken cancellationToken = default);
}
