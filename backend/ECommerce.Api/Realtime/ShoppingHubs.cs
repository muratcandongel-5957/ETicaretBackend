using ECommerce.Application.Abstractions.Services;
using ECommerce.Api.Identity;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.SignalR;

namespace ECommerce.Api.Realtime;

public interface IBasketHubClient
{
    Task BasketChanged();
}

public interface IOrderHubClient
{
    Task OrderChanged(Guid orderId);
}

[Authorize]
public sealed class BasketHub : Hub<IBasketHubClient>;

[RolePermissionFilter(Permissions.OrderRead)]
public sealed class OrderHub : Hub<IOrderHubClient>
{
    internal const string Group = "order-admins";

    public override Task OnConnectedAsync() => Groups.AddToGroupAsync(Context.ConnectionId, Group);
}

internal sealed class SignalRShoppingChangePublisher(IHubContext<BasketHub, IBasketHubClient> baskets,
    IHubContext<OrderHub, IOrderHubClient> orders, ILogger<SignalRShoppingChangePublisher> logger)
    : IShoppingChangePublisher
{
    public Task BasketChangedAsync(Guid userId) =>
        PublishAsync(() => baskets.Clients.User(userId.ToString()).BasketChanged(), nameof(BasketChangedAsync));

    public Task OrderChangedAsync(Guid orderId) =>
        PublishAsync(() => orders.Clients.Group(OrderHub.Group).OrderChanged(orderId), nameof(OrderChangedAsync));

    private async Task PublishAsync(Func<Task> send, string eventName)
    {
        try
        {
            await send();
        }
        catch (Exception exception)
        {
            logger.LogWarning(exception, "Alışveriş olayı yayınlanamadı. {EventName}", eventName);
        }
    }
}
