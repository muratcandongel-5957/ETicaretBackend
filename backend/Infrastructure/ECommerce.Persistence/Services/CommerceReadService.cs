using ECommerce.Application.Abstractions.Services;
using ECommerce.Domain.Entities;
using ECommerce.Persistence.Contexts;
using Microsoft.EntityFrameworkCore;

namespace ECommerce.Persistence.Services;

/// <summary>Müşteri ve siparişleri takip kapalı sorgularla okur.</summary>
public sealed class CommerceReadService(ECommerceDbContext dbContext) : ICommerceReadService
{
    public async Task<IReadOnlyList<Customer>> GetCustomersAsync(
        CancellationToken cancellationToken = default) =>
        await dbContext.Customers.AsNoTracking()
            .OrderBy(customer => customer.Name).ThenBy(customer => customer.Id)
            .ToListAsync(cancellationToken);

    public Task<Customer?> GetCustomerAsync(Guid id, CancellationToken cancellationToken = default) =>
        dbContext.Customers.AsNoTracking()
            .FirstOrDefaultAsync(customer => customer.Id == id, cancellationToken);

    public async Task<IReadOnlyList<Order>> GetOrdersAsync(CancellationToken cancellationToken = default) =>
        await dbContext.Orders.AsNoTracking().Include(order => order.Products).Include(order => order.Lines)
            .AsSplitQuery()
            .OrderByDescending(order => order.CreatedDate).ThenBy(order => order.Id)
            .ToListAsync(cancellationToken);

    public Task<Order?> GetOrderAsync(Guid id, CancellationToken cancellationToken = default) =>
        dbContext.Orders.AsNoTracking().Include(order => order.Customer).Include(order => order.Products).Include(order => order.Lines)
            .AsSplitQuery()
            .FirstOrDefaultAsync(order => order.Id == id, cancellationToken);
}
