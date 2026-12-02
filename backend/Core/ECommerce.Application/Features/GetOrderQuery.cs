using ECommerce.Application.Abstractions.Services;
using ECommerce.Application.Abstractions.Storage;
using ECommerce.Application.Messaging;
using ECommerce.Domain.Entities;

namespace ECommerce.Application.Features;

public sealed record GetOrderQuery(Guid Id) : IQuery<Order?>;
public sealed class GetOrderQueryHandler(ICommerceReadService service) : IRequestHandler<GetOrderQuery, Order?>
{
    public Task<Order?> Handle(GetOrderQuery r, CancellationToken cancellationToken) =>
        service.GetOrderAsync(r.Id, cancellationToken);
}
