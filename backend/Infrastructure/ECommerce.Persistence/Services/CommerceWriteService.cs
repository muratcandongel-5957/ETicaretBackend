using ECommerce.Application.Abstractions.Services;
using ECommerce.Domain.Entities;
using ECommerce.Persistence.Contexts;
using Microsoft.EntityFrameworkCore;

namespace ECommerce.Persistence.Services;

/// <summary>İlişkileri doğrular ve değişiklikleri tek DbContext üzerinden kaydeder.</summary>
public sealed class CommerceWriteService(ECommerceDbContext dbContext) : ICommerceWriteService
{
    public async Task<Product?> UpdateProductAsync(Guid id, Product changes,
        CancellationToken cancellationToken = default)
    {
        var product = await dbContext.Products.FindAsync([id], cancellationToken);
        if (product is null)
        {
            return null;
        }

        product.Name = changes.Name;
        product.Stock = changes.Stock;
        product.Price = changes.Price;
        await dbContext.SaveChangesAsync(cancellationToken);
        return product;
    }

    public async Task<Customer> CreateCustomerAsync(Customer customer,
        CancellationToken cancellationToken = default)
    {
        customer.Id = Guid.NewGuid();
        dbContext.Customers.Add(customer);
        await dbContext.SaveChangesAsync(cancellationToken);
        return customer;
    }

    public async Task<Customer?> UpdateCustomerAsync(Guid id, Customer changes,
        CancellationToken cancellationToken = default)
    {
        var customer = await dbContext.Customers.FindAsync([id], cancellationToken);
        if (customer is null)
        {
            return null;
        }

        customer.Name = changes.Name;
        await dbContext.SaveChangesAsync(cancellationToken);
        return customer;
    }

    public async Task<Order> CreateOrderAsync(Order order, IReadOnlyCollection<Guid> productIds,
        CancellationToken cancellationToken = default)
    {
        await ValidateCustomerAsync(order.CustomerId, cancellationToken);
        var products = await LoadProductsAsync(productIds, cancellationToken);

        order.Id = Guid.NewGuid();
        foreach (var product in products)
        {
            order.Products.Add(product);
        }

        dbContext.Orders.Add(order);
        await dbContext.SaveChangesAsync(cancellationToken);
        return order;
    }

    public async Task<Order?> UpdateOrderAsync(Guid id, Order changes, IReadOnlyCollection<Guid> productIds,
        CancellationToken cancellationToken = default)
    {
        var order = await dbContext.Orders.Include(item => item.Products).Include(item => item.Lines)
            .AsSplitQuery()
            .FirstOrDefaultAsync(item => item.Id == id, cancellationToken);
        if (order is null)
        {
            return null;
        }

        if (order.BasketId.HasValue)
        {
            if (changes.CustomerId != order.CustomerId || !productIds.ToHashSet().SetEquals(order.Lines.Select(l => l.ProductId)))
                throw new ArgumentException("Sepetten oluşturulan siparişin müşterisi ve ürünleri değiştirilemez.");

            order.Description = changes.Description;
            order.Address = changes.Address;
            await dbContext.SaveChangesAsync(cancellationToken);
            return order;
        }

        await ValidateCustomerAsync(changes.CustomerId, cancellationToken);
        var products = await LoadProductsAsync(productIds, cancellationToken);

        order.CustomerId = changes.CustomerId;
        order.Description = changes.Description;
        order.Address = changes.Address;
        order.Products.Clear();
        foreach (var product in products)
        {
            order.Products.Add(product);
        }

        await dbContext.SaveChangesAsync(cancellationToken);
        return order;
    }

    private async Task ValidateCustomerAsync(Guid customerId, CancellationToken cancellationToken)
    {
        if (customerId == Guid.Empty ||
            !await dbContext.Customers.AnyAsync(customer => customer.Id == customerId, cancellationToken))
        {
            throw new ArgumentException("CustomerId mevcut bir müşterinin Guid kimliği olmalıdır.");
        }
    }

    private async Task<IReadOnlyList<Product>> LoadProductsAsync(
        IReadOnlyCollection<Guid> productIds, CancellationToken cancellationToken)
    {
        if (productIds.Contains(Guid.Empty))
        {
            throw new ArgumentException("ProductIds geçerli Guid kimlikleri içermelidir.");
        }

        var distinctIds = productIds.Distinct().ToArray();
        var products = await dbContext.Products
            .Where(product => distinctIds.Contains(product.Id))
            .ToListAsync(cancellationToken);
        if (products.Count != distinctIds.Length)
        {
            throw new ArgumentException("ProductIds içinde bulunamayan ürün kimliği var.");
        }

        return products;
    }
}
