using ECommerce.Application.Abstractions.Services;
using ECommerce.Application.Abstractions.Storage;
using ECommerce.Application.Messaging;
using ECommerce.Domain.Entities;

namespace ECommerce.Application.Features;

public sealed record CreateOrderCommand(Order Order, IReadOnlyCollection<Guid> ProductIds) : ICommand<Order>;
public sealed class CreateOrderCommandHandler(ICommerceWriteService service, IShoppingChangePublisher events)
    : IRequestHandler<CreateOrderCommand, Order>
{
    public async Task<Order> Handle(CreateOrderCommand r, CancellationToken cancellationToken)
    {
        var order = await service.CreateOrderAsync(r.Order, r.ProductIds, cancellationToken);
        await events.OrderChangedAsync(order.Id);
        return order;
    }
}
