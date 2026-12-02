using ECommerce.Application.Abstractions.Services;
using ECommerce.Application.Abstractions.Storage;
using ECommerce.Application.Messaging;
using ECommerce.Domain.Entities;

namespace ECommerce.Application.Features;

public sealed record UpdateOrderCommand(Guid Id, Order Changes, IReadOnlyCollection<Guid> ProductIds) : ICommand<Order?>;
public sealed class UpdateOrderCommandHandler(ICommerceWriteService service) : IRequestHandler<UpdateOrderCommand, Order?>
{
    public Task<Order?> Handle(UpdateOrderCommand r, CancellationToken cancellationToken) =>
        service.UpdateOrderAsync(r.Id, r.Changes, r.ProductIds, cancellationToken);
}
