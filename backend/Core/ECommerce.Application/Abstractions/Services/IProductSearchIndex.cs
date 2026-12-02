namespace ECommerce.Application.Abstractions.Services;

public sealed record ProductSearchDocument(Guid Id, string Name, int Stock, long Price,
    DateTime CreatedDate, DateTime? UpdatedDate);

public sealed record ProductSearchQuery(string? Name, long? MinPrice, long? MaxPrice,
    bool InStock, int Page, int PageSize);

public sealed record ProductSearchPage(IReadOnlyList<ProductSearchDocument> Items,
    long TotalCount, int Page, int PageSize);

/// <summary>Ürün arama indeksinin teknoloji bağımsız sözleşmesi.</summary>
public interface IProductSearchIndex
{
    bool Enabled { get; }
    Task RecreateAsync(CancellationToken cancellationToken = default);
    Task UpsertAsync(ProductSearchDocument product, bool waitForRefresh = true, CancellationToken cancellationToken = default);
    Task RefreshAsync(CancellationToken cancellationToken = default);
    Task DeleteAsync(Guid id, CancellationToken cancellationToken = default);
    Task<ProductSearchPage> SearchAsync(ProductSearchQuery query, CancellationToken cancellationToken = default);
}
