using ECommerce.Application.Abstractions.Services;
using ECommerce.Application.Repositories.Product;
using ECommerce.Domain.Entities;
using Microsoft.EntityFrameworkCore;

namespace ECommerce.Persistence.Services;

/// <summary>
/// Ürün listeleme isteğini Application sözleşmesi üzerinden PostgreSQL repository'sine iletir.
/// Eğitmenin örneğindeki gibi veri kullanan somut servis Persistence katmanında tutulur.
/// </summary>
public sealed class ProductService(
    IProductReadRepository productReadRepository,
    IProductWriteRepository productWriteRepository) : IProductService
{
    /// <inheritdoc />
    public async Task<IReadOnlyList<Product>> GetProductsAsync(CancellationToken cancellationToken = default) =>
        await productReadRepository.GetAll(tracking: false)
            .OrderBy(product => product.Name)
            .ThenBy(product => product.Id)
            .ToListAsync(cancellationToken);

    /// <inheritdoc />
    public async Task<PagedResult<Product>> GetProductsPageAsync(int page, int pageSize,
        CancellationToken cancellationToken = default)
    {
        var query = productReadRepository.GetAll(tracking: false);
        var totalCount = await query.CountAsync(cancellationToken);
        var offset = ((long)page - 1) * pageSize;
        if (offset > int.MaxValue)
        {
            return new PagedResult<Product>([], totalCount, page, pageSize);
        }

        var items = await query
            .OrderBy(product => product.Name)
            .ThenBy(product => product.Id)
            .Skip((int)offset)
            .Take(pageSize)
            .ToListAsync(cancellationToken);

        return new PagedResult<Product>(items, totalCount, page, pageSize);
    }

    /// <inheritdoc />
    public Task<Product?> GetProductAsync(Guid id, CancellationToken cancellationToken = default) =>
        productReadRepository.FindAsync(id, tracking: false, cancellationToken: cancellationToken);

    /// <inheritdoc />
    public async Task<Product> CreateProductAsync(Product product, CancellationToken cancellationToken = default)
    {
        product.Id = Guid.NewGuid();
        await productWriteRepository.AddAsync(product, cancellationToken);
        await productWriteRepository.SaveAsync(cancellationToken);
        return product;
    }

    /// <inheritdoc />
    public async Task<bool> DeleteProductAsync(Guid id, CancellationToken cancellationToken = default)
    {
        if (!await productWriteRepository.RemoveAsync(id, cancellationToken))
        {
            return false;
        }

        await productWriteRepository.SaveAsync(cancellationToken);
        return true;
    }
}
