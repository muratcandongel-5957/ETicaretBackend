using Microsoft.AspNetCore.SignalR;

namespace ECommerce.Api.Realtime;

public sealed record ProductChangedEvent(Guid ProductId, string Change);

public interface IProductHubClient
{
    Task ProductChanged(ProductChangedEvent change);
}

// Ürün listeleri herkese açık. İstemciden sunucuya çağrılabilecek işlem yok.
public sealed class ProductHub : Hub<IProductHubClient>;
