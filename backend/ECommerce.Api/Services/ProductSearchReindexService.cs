using ECommerce.Application.Abstractions.Services;
using ECommerce.Persistence.Contexts;
using Microsoft.EntityFrameworkCore;

namespace ECommerce.Api.Services;

/// <summary>Başlangıçta PostgreSQL ürünlerinden arama indeksini yeniden kurar.</summary>
public sealed class ProductSearchReindexService(
    IServiceScopeFactory scopeFactory, ILogger<ProductSearchReindexService> logger) : IHostedService
{
    public async Task StartAsync(CancellationToken stoppingToken)
    {
        using var scope = scopeFactory.CreateScope();
        var search = scope.ServiceProvider.GetRequiredService<IProductSearchIndex>();
        if (!search.Enabled) return;

        try
        {
            var db = scope.ServiceProvider.GetRequiredService<ECommerceDbContext>();
            // Veritabanı erişimini indeks silinmeden önce doğrula.
            await db.Products.AsNoTracking().AnyAsync(stoppingToken);
            await search.RecreateAsync(stoppingToken);
            var count = 0;
            while (true)
            {
                var batch = await db.Products.AsNoTracking()
                    .OrderBy(product => product.Id)
                    .Skip(count)
                    .Take(200)
                    .Select(product => new ProductSearchDocument(product.Id, product.Name,
                        product.Stock, product.Price, product.CreatedDate, product.UpdatedDate))
                    .ToListAsync(stoppingToken);
                if (batch.Count == 0) break;
                foreach (var product in batch)
                    await search.UpsertAsync(product, waitForRefresh: false, cancellationToken: stoppingToken);
                count += batch.Count;
            }
            await search.RefreshAsync(stoppingToken);
            logger.LogInformation("Elasticsearch ürün indeksi oluşturuldu: {Count} ürün.", count);
        }
        catch (Exception exception) when (exception is not OperationCanceledException)
        {
            logger.LogWarning(exception, "Ürün arama indeksi kurulamadı. Elasticsearch ve PostgreSQL bağlantılarını kontrol edip API'yi yeniden başlatın.");
        }
    }

    public Task StopAsync(CancellationToken cancellationToken) => Task.CompletedTask;
}
