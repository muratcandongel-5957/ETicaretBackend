using ECommerce.Domain.Entities;

namespace ECommerce.Application.Abstractions.Services;

/// <summary>
/// API'nin ürün kullanım senaryosuna eriştiği sözleşme.
/// Sunum katmanı somut servis uygulamasına bağımlı olmaz.
/// </summary>
public interface IProductService
{
    /// <summary>Ürünleri asenkron listeler; iptal isteğini alt katmana iletir.</summary>
    Task<IReadOnlyList<Product>> GetProductsAsync(CancellationToken cancellationToken = default);
    Task<PagedResult<Product>> GetProductsPageAsync(int page, int pageSize,
        CancellationToken cancellationToken = default);
    Task<Product?> GetProductAsync(Guid id, CancellationToken cancellationToken = default);
    Task<Product> CreateProductAsync(Product product, CancellationToken cancellationToken = default);
    Task<bool> DeleteProductAsync(Guid id, CancellationToken cancellationToken = default);
}
