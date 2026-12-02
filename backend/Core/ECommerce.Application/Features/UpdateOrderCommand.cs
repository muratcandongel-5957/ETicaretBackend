using ECommerce.Application.Abstractions.Services;
using ECommerce.Application.Abstractions.Storage;
using ECommerce.Application.Messaging;
using ECommerce.Domain.Entities;

namespace ECommerce.Application.Features;

public sealed record UpdateOrderCommand(Guid Id, Order Changes, IReadOnlyCollection<Guid> ProductIds) : ICommand<Order?>;
public sealed class UpdateOrderCommandHandler(ICommerceWriteService service, IShoppingChangePublisher events)
    : IRequestHandler<UpdateOrderCommand, Order?>
{
    public async Task<Order?> Handle(UpdateOrderCommand r, CancellationToken cancellationToken)
    {
        var order = await service.UpdateOrderAsync(r.Id, r.Changes, r.ProductIds, cancellationToken);
        if (order is not null) await events.OrderChangedAsync(order.Id);
        return order;
    }
}
