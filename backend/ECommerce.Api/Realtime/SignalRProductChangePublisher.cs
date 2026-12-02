using ECommerce.Application.Abstractions.Services;
using Microsoft.AspNetCore.SignalR;

namespace ECommerce.Api.Realtime;

internal sealed class SignalRProductChangePublisher(IHubContext<ProductHub, IProductHubClient> hub,
    ILogger<SignalRProductChangePublisher> logger) : IProductChangePublisher
{
    public async Task PublishAsync(Guid productId, ProductChange change)
    {
        try
        {
            await hub.Clients.All.ProductChanged(new(productId, change.ToString().ToLowerInvariant()));
        }
        catch (Exception exception)
        {
            // Bu noktada veritabanındaki değişiklik tamamlanmıştır.
            logger.LogWarning(exception, "Ürün değişikliği yayınlanamadı. {ProductId} {ProductChange}", productId, change);
        }
    }
}
