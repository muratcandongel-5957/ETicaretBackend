using ECommerce.Application.Abstractions.Services;
using ECommerce.Application.Abstractions.Storage;
using ECommerce.Application.Messaging;
using ECommerce.Domain.Entities;

namespace ECommerce.Application.Features;

public sealed record CreateOrderCommand(Order Order, IReadOnlyCollection<Guid> ProductIds) : ICommand<Order>;
public sealed class CreateOrderCommandHandler(ICommerceWriteService service) : IRequestHandler<CreateOrderCommand, Order>
{
    public Task<Order> Handle(CreateOrderCommand r, CancellationToken cancellationToken) =>
        service.CreateOrderAsync(r.Order, r.ProductIds, cancellationToken);
}
