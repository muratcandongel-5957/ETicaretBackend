using ECommerce.Application.Abstractions.Services;
using ECommerce.Application.Abstractions.Storage;
using ECommerce.Domain.Entities;
using Microsoft.Extensions.Logging;
namespace ECommerce.Infrastructure.Services;
public sealed class ProductSideEffects(IProductSearchIndex index, IStorage storage,
    ILogger<ProductSideEffects> logger) : IProductSideEffects
{
    public async Task SavedAsync(Product product, CancellationToken ct)
    {
        if (!index.Enabled) return;
        try { await index.UpsertAsync(new(product.Id, product.Name, product.Stock, product.Price,
            product.CreatedDate, product.UpdatedDate), cancellationToken: ct); }
        catch (Exception e) when (e is not OperationCanceledException)
        { logger.LogWarning(e, "Ürün {ProductId} arama indeksine yazılamadı.", product.Id); }
    }
    public async Task DeletedAsync(Guid id, CancellationToken ct)
    {
        if (index.Enabled)
        {
            try { await index.DeleteAsync(id, ct); }
            catch (Exception e) when (e is not OperationCanceledException)
            { logger.LogWarning(e, "Ürün {ProductId} indeksten silinemedi.", id); }
        }
        try { await storage.DeleteAllAsync(id.ToString("N")); }
        catch (Exception e) when (e is not OperationCanceledException)
        { logger.LogWarning(e, "Ürün {ProductId} görselleri silinemedi.", id); }
    }
}
